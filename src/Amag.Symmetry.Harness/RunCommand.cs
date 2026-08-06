using System.Text.Json;
using Amag.Symmetry.Harness.Arms;
using Amag.Symmetry.Harness.Grading;
using Amag.Symmetry.Harness.Mcp;
using Amag.Symmetry.Harness.Models;
using Amag.Symmetry.Harness.Rag;
using Amag.Symmetry.Harness.Reporting;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Logging;

namespace Amag.Symmetry.Harness;

/// <summary>
/// Orchestrates a full evaluation run: for each question, Arm A runs first and its raw response
/// becomes that run's ground truth, then Arm B (no RAG) and Arm C (RAG) run against the same
/// live moment and are graded against it. Repeats N times per question (default 5) so run-to-run
/// variance is visible, not just a single-shot number.
/// </summary>
public static class RunCommand
{
    public static async Task<int> RunAsync(string harnessRoot, string repoRoot, string[] args)
    {
        var questionsPath = GetOption(args, "--questions") ?? Path.Combine(harnessRoot, "Questions", "questions.json");
        var outDir = GetOption(args, "--out") ?? Path.Combine(harnessRoot, "results", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        var repeat = int.Parse(GetOption(args, "--repeat") ?? "5");
        var apiBaseUrl = GetOption(args, "--api-base-url") ?? "http://localhost:5096";
        var mcpExePath = GetOption(args, "--mcp-exe") ?? Path.GetFullPath(Path.Combine(repoRoot, "src", "Amag.Symmetry.Mcp", "bin", "Debug", "net8.0", "Amag.Symmetry.Mcp.exe"));

        var questions = JsonSerializer.Deserialize<List<Question>>(await File.ReadAllTextAsync(questionsPath), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"No questions loaded from {questionsPath}");

        Console.WriteLine($"Loaded {questions.Count} questions. Repeat={repeat}. Output -> {outDir}");

        using var loggerFactory = LoggerFactory.Create(b => b.AddSimpleConsole(o => o.SingleLine = true).SetMinimumLevel(LogLevel.Warning));
        var logger = loggerFactory.CreateLogger("Harness");

        using var httpClient = new HttpClient { BaseAddress = new Uri(apiBaseUrl) };
        var directApiRunner = new DirectApiRunner(httpClient);

        var anthropicClient = new AnthropicClient();

        await using var mcpClient = await HarnessMcpClient.StartAsync(mcpExePath, apiBaseUrl, logger, CancellationToken.None);
        var mcpTools = await mcpClient.ListToolsAsync(CancellationToken.None);
        Console.WriteLine($"MCP server started, {mcpTools.Count} tools listed.");

        using var embedder = await Embedder.LoadAsync(Path.Combine(harnessRoot, "Models", "all-MiniLM-L6-v2"));
        var retriever = Retriever.Load(Store.DefaultPath(harnessRoot), embedder);

        var runnerB = new McpToolUseRunner(anthropicClient, mcpClient, retriever: null, Model.ClaudeSonnet5);
        var runnerC = new McpToolUseRunner(anthropicClient, mcpClient, retriever, Model.ClaudeSonnet5);
        var judge = new AnswerJudge(anthropicClient);

        var results = new List<ArmResult>();

        for (var run = 1; run <= repeat; run++)
        {
            foreach (var question in questions)
            {
                Console.WriteLine($"[run {run}/{repeat}] {question.Id}: {question.Text}");

                var armA = await directApiRunner.RunAsync(question, CancellationToken.None);
                results.Add(new ArmResult(question.Id, "A", run, armA.Success, armA.LatencyMs, 0, 0, 0, [], 1.0, null, null, "n/a", null, armA.ResponseBody, armA.ErrorMessage));

                if (!armA.Success)
                {
                    Console.WriteLine($"  Arm A FAILED: {armA.ErrorMessage} - skipping B/C for this run (no ground truth to grade against).");
                    continue;
                }

                foreach (var (armName, runner) in new (string, McpToolUseRunner)[] { ("B", runnerB), ("C", runnerC) })
                {
                    try
                    {
                        var armResult = await runner.RunAsync(question, mcpTools, CancellationToken.None);
                        var toolMatch = ToolMatchScorer.Score(question.ExpectedTools, armResult.ToolsCalled);
                        var judgment = await judge.ScoreAsync(question.AnswerCheckField, question.JudgeRubric, armA.ResponseBody, armResult.FinalAnswerText, CancellationToken.None);

                        results.Add(new ArmResult(question.Id, armName, run, true, armResult.LatencyMs, armResult.InputTokens, armResult.OutputTokens, armResult.CostUsd,
                            armResult.ToolsCalled, toolMatch, null, judgment.Score, judgment.Method, judgment.Rationale, armResult.FinalAnswerText, null));

                        Console.WriteLine($"  Arm {armName}: {armResult.LatencyMs}ms, tools=[{string.Join(",", armResult.ToolsCalled)}], toolMatch={toolMatch}, answerScore={judgment.Score} ({judgment.Method})");
                    }
                    catch (Exception ex)
                    {
                        results.Add(new ArmResult(question.Id, armName, run, false, 0, 0, 0, 0, [], 0, null, null, "n/a", null, "", ex.Message));
                        Console.WriteLine($"  Arm {armName} EXCEPTION: {ex.Message}");
                    }
                }
            }
        }

        Directory.CreateDirectory(outDir);
        var csvPath = Path.Combine(outDir, "results.csv");
        var reportPath = Path.Combine(outDir, "report.md");
        ResultsWriter.WriteCsv(csvPath, results);
        ResultsWriter.WriteMarkdownReport(reportPath, results);

        Console.WriteLine();
        Console.WriteLine($"Done. {results.Count} rows written to:");
        Console.WriteLine($"  {csvPath}");
        Console.WriteLine($"  {reportPath}");

        return 0;
    }

    private static string? GetOption(string[] args, string name)
    {
        var idx = Array.IndexOf(args, name);
        return idx >= 0 && idx + 1 < args.Length ? args[idx + 1] : null;
    }
}
