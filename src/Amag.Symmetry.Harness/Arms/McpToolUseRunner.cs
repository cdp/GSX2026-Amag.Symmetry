using System.Diagnostics;
using System.Text.Json;
using Amag.Symmetry.Harness.Mcp;
using Amag.Symmetry.Harness.Models;
using Amag.Symmetry.Harness.Rag;
using Anthropic;
using Anthropic.Models.Messages;
using ModelContextProtocol.Client;

namespace Amag.Symmetry.Harness.Arms;

public sealed record McpArmResult(string FinalAnswerText, List<string> ToolsCalled, long LatencyMs, long InputTokens, long OutputTokens, double CostUsd);

/// <summary>
/// Shared engine for Arm B (no RAG) and Arm C (RAG) - identical Anthropic tool-use loop against
/// the real spawned MCP server, differing only in whether retrieved doc chunks are injected into
/// the system prompt before the first call. Every tool execution routes through
/// HarnessMcpClient.CallToolAsync, so the mutating-tool safety guard applies uniformly to both arms.
/// </summary>
public sealed class McpToolUseRunner
{
    private const int MaxToolIterations = 6;
    private const int RagTopK = 5;

    // Some tools return genuinely huge payloads with no pagination - list_outstanding_alarms
    // returns a real, measured 4.2MB (~1.4M tokens) on this live system, vs. e.g. list_devices'
    // full 668-device list at a comfortable 88KB. Fed back into the conversation uncapped, the
    // alarm case alone (let alone the model chaining a second large call within its 6-iteration
    // budget) blew the prompt past 1.4M tokens and hard-failed the API call - confirmed live
    // (Q05/Q06). 150,000 chars is deliberately picked to comfortably clear ordinary-but-sizable
    // responses like the full device list (no truncation at all below this) while still applying
    // real truncation to genuine outliers like the alarm firehose. Capped here, not at the MCP
    // server, since a real user hitting this from Claude Desktop/Code would want the truncation
    // to be an eval-harness concern, not a change to the tool's actual production behavior.
    private const int MaxToolResultChars = 150_000;

    // Cached reference rates - verify against https://platform.claude.com/docs/en/pricing.md
    // before trusting the cost column for anything beyond rough comparison between arms.
    private static readonly Dictionary<Model, (double InputPerMTok, double OutputPerMTok)> Pricing = new()
    {
        [Model.ClaudeSonnet5] = (3.00, 15.00),
        [Model.ClaudeHaiku4_5] = (1.00, 5.00),
    };

    private readonly IAnthropicClient _anthropicClient;
    private readonly HarnessMcpClient _mcpClient;
    private readonly Retriever? _retriever;
    private readonly Model _model;

    /// <param name="retriever">Pass null for Arm B (no RAG); pass a loaded Retriever for Arm C.</param>
    public McpToolUseRunner(IAnthropicClient anthropicClient, HarnessMcpClient mcpClient, Retriever? retriever, Model model)
    {
        _anthropicClient = anthropicClient;
        _mcpClient = mcpClient;
        _retriever = retriever;
        _model = model;
    }

    public async Task<McpArmResult> RunAsync(Question question, IList<McpClientTool> mcpTools, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var toolsCalled = new List<string>();
        long totalInputTokens = 0;
        long totalOutputTokens = 0;

        var anthropicTools = mcpTools.Select(ConvertToAnthropicTool).ToList();
        var systemPrompt = BuildSystemPrompt(question);

        var messages = new List<MessageParam> { new() { Role = Role.User, Content = question.Text } };
        var finalText = "";

        for (var iteration = 0; iteration < MaxToolIterations; iteration++)
        {
            var response = await _anthropicClient.Messages.Create(new MessageCreateParams
            {
                Model = _model,
                // 1024 was too tight for questions that summarize large datasets (device/alarm
                // lists) - confirmed live: Q02/Q03/Q05/Q14/Q15 answers were landing at ~1024-1300
                // output tokens across every run, both arms, cut off mid-sentence, which was
                // injecting judge-score noise unrelated to RAG (grading "did it finish in time"
                // instead of "was it correct"). 4096 still wasn't always enough for Q03
                // specifically (multi-category enumeration) - some runs spent the whole budget
                // before emitting any visible text, tripping the empty-response guard below.
                MaxTokens = 8192,
                System = systemPrompt,
                Messages = messages,
                Tools = anthropicTools,
            }, cancellationToken);

            totalInputTokens += response.Usage.InputTokens;
            totalOutputTokens += response.Usage.OutputTokens;

            var assistantContent = new List<ContentBlockParam>();
            var toolResultContent = new List<ContentBlockParam>();
            var sawToolUse = false;
            var sawTextThisIteration = false;

            foreach (var block in response.Content)
            {
                if (block.TryPickText(out var textBlock))
                {
                    sawTextThisIteration = true;
                    finalText = textBlock.Text;
                    assistantContent.Add(new ContentBlockParam(new TextBlockParam(textBlock.Text), null));
                }
                else if (block.TryPickToolUse(out var toolUse))
                {
                    sawToolUse = true;
                    assistantContent.Add(new ContentBlockParam(new ToolUseBlockParam { ID = toolUse.ID, Name = toolUse.Name, Input = toolUse.Input }, null));
                    toolsCalled.Add(toolUse.Name);

                    var args = toolUse.Input.ToDictionary(kv => kv.Key, kv => (object?)kv.Value);
                    var (success, resultText, _) = await _mcpClient.CallToolAsync(toolUse.Name, args, cancellationToken);
                    toolResultContent.Add(new ContentBlockParam(new ToolResultBlockParam { ToolUseID = toolUse.ID, Content = TruncateToolResult(resultText), IsError = !success }, null));
                }

                // Anything else (a Thinking/RedactedThinking block, most likely) is silently
                // skipped rather than added to assistantContent - fine on its own, but if that
                // was the ONLY block in the response (no text, no tool_use), the loop below would
                // previously treat "no tool_use" as "done" and hand back an EMPTY finalText as if
                // it were a real, completed answer. Confirmed live: Q03 (a multi-category
                // enumeration question) was silently returning "" for its final answer in nearly
                // every run, both arms - the model was running out of its token budget mid-
                // thinking on the synthesis turn, and the resulting blank text was reaching the
                // judge and scoring a legitimate-looking 0.00, indistinguishable from "the model
                // actually answered and got it wrong." That's a harness bug, not a RAG signal.
            }

            if (!sawToolUse && !sawTextThisIteration)
            {
                throw new InvalidOperationException(
                    $"Model response for '{question.Id}' iteration {iteration} contained neither text nor a tool call " +
                    $"(stop_reason={response.StopReason}, output_tokens={response.Usage.OutputTokens}) - likely hit MaxTokens " +
                    "mid-thinking before producing any visible output. Treating as a failed run rather than a blank answer.");
            }

            messages.Add(new MessageParam { Role = Role.Assistant, Content = assistantContent });

            if (!sawToolUse)
            {
                break;
            }

            messages.Add(new MessageParam { Role = Role.User, Content = toolResultContent });
        }

        stopwatch.Stop();
        var cost = ComputeCost(totalInputTokens, totalOutputTokens);
        return new McpArmResult(finalText, toolsCalled, stopwatch.ElapsedMilliseconds, totalInputTokens, totalOutputTokens, cost);
    }

    private static string TruncateToolResult(string text) => text.Length > MaxToolResultChars
        ? text[..MaxToolResultChars] + $"\n\n[...truncated by eval harness, {text.Length} chars total. This tool returned an unusually large result - if you need specific records, prefer a more targeted search/filter instead of listing everything.]"
        : text;

    private string BuildSystemPrompt(Question question)
    {
        const string basePrompt = "You are a helpful assistant answering questions about an AMAG Symmetry access-control system using the provided tools. Give a direct, concise final answer once you have the information you need.";

        if (_retriever is null)
        {
            return basePrompt;
        }

        var chunks = _retriever.Search(question.Text, topK: RagTopK);
        if (chunks.Count == 0)
        {
            return basePrompt;
        }

        var notes = string.Join("\n\n", chunks.Select((c, i) => $"[{i + 1}] ({c.Chunk.SourceTitle})\n{c.Chunk.Text}"));
        return $"{basePrompt}\n\nBackground notes from this project's internal documentation (may cover gotchas the tool descriptions don't). These supplement, not replace, the tool schemas below.\n\n{notes}";
    }

    private static ToolUnion ConvertToAnthropicTool(McpClientTool tool)
    {
        var schema = tool.JsonSchema;
        var properties = schema.TryGetProperty("properties", out var propsEl)
            ? propsEl.EnumerateObject().ToDictionary(p => p.Name, p => p.Value)
            : [];
        var required = schema.TryGetProperty("required", out var reqEl) && reqEl.ValueKind == JsonValueKind.Array
            ? reqEl.EnumerateArray().Select(e => e.GetString()!).ToList()
            : [];

        var inputSchema = new InputSchema
        {
            Type = schema.TryGetProperty("type", out var typeEl) ? typeEl : JsonSerializer.SerializeToElement("object"),
            Properties = properties,
            Required = required,
        };

        var toolDef = new Tool
        {
            Name = tool.Name,
            Description = tool.Description,
            InputSchema = inputSchema,
        };

        return new ToolUnion(toolDef, null);
    }

    private double ComputeCost(long inputTokens, long outputTokens)
    {
        if (!Pricing.TryGetValue(_model, out var rates))
        {
            return 0;
        }

        return (inputTokens / 1_000_000.0 * rates.InputPerMTok) + (outputTokens / 1_000_000.0 * rates.OutputPerMTok);
    }
}
