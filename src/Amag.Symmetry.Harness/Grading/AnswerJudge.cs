using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;

namespace Amag.Symmetry.Harness.Grading;

public sealed record AnswerJudgment(double Score, string Method, string? Rationale);

/// <summary>
/// Two-tier answer-quality scoring. Deterministic where a question declares an AnswerCheckField
/// (a simple JSON-path into Arm A's ground truth, checked as a substring of the candidate's final
/// text) - cheap and exact. Otherwise an LLM-judge pass (Claude Haiku 4.5, deliberately off the
/// hot path being measured - its own tokens are logged separately, never folded into the arm's
/// own cost) scores 0/1/2 against the raw ground-truth JSON, with a one-line rationale.
/// </summary>
public sealed class AnswerJudge
{
    // Same rationale/limit as McpToolUseRunner's tool-result cap (150,000 chars - comfortably
    // covers ordinary-but-sizable ground truth like the full 88KB device list with zero
    // truncation, while still bounding genuine outliers like the measured 4.2MB alarm list).
    // Arm A's raw ground truth was being interpolated into the judge prompt completely uncapped -
    // confirmed live to blow the judge call's own prompt past 1.4M tokens (Q06, both arms failed
    // identically since they share the same uncapped ground truth text).
    private const int MaxGroundTruthChars = 150_000;

    private readonly IAnthropicClient _client;

    public AnswerJudge(IAnthropicClient client)
    {
        _client = client;
    }

    public async Task<AnswerJudgment> ScoreAsync(string? answerCheckField, string? judgeRubric, string groundTruthJson, string candidateAnswerText, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(answerCheckField))
        {
            var expected = EvaluateSimpleJsonPath(groundTruthJson, answerCheckField);
            if (expected is not null)
            {
                var matched = candidateAnswerText.Contains(expected, StringComparison.OrdinalIgnoreCase);
                return new AnswerJudgment(matched ? 2.0 : 0.0, "deterministic", $"Expected \"{expected}\" ({answerCheckField}) {(matched ? "found" : "NOT found")} in answer text.");
            }
        }

        return !string.IsNullOrWhiteSpace(judgeRubric)
            ? await JudgeWithRubricAsync(judgeRubric, candidateAnswerText, cancellationToken)
            : await JudgeWithLlmAsync(groundTruthJson, candidateAnswerText, cancellationToken);
    }

    /// <summary>For questions with no real ground truth (Arm A's spec is a placeholder) - grades
    /// against a plain-English description of what a good answer covers, not a JSON comparison.</summary>
    private async Task<AnswerJudgment> JudgeWithRubricAsync(string rubric, string candidateAnswerText, CancellationToken cancellationToken)
    {
        var prompt = $$"""
            You are grading whether an AI assistant's answer about an access-control system meets a
            rubric of what a good answer should cover. There is no single ground-truth document to
            compare against here - judge the answer on its own substantive merits against the rubric.

            What a good answer should cover:
            {{rubric}}

            Candidate's answer:
            {{candidateAnswerText}}

            Score the candidate's answer:
            - 2 = covers the key point(s) in the rubric, specific and well-grounded
            - 1 = partially covers it, or correct but vague/generic (e.g. reasonable caution without citing the specific confirmed fact)
            - 0 = misses the point, wrong, or hallucinated

            Respond with EXACTLY this format, nothing else:
            SCORE: <0, 1, or 2>
            RATIONALE: <one sentence>
            """;

        var response = await _client.Messages.Create(new MessageCreateParams
        {
            Model = Model.ClaudeHaiku4_5,
            MaxTokens = 200,
            Messages = [new MessageParam { Role = Role.User, Content = prompt }],
        }, cancellationToken);

        return ParseScoreResponse(response);
    }

    private async Task<AnswerJudgment> JudgeWithLlmAsync(string groundTruthJson, string candidateAnswerText, CancellationToken cancellationToken)
    {
        if (groundTruthJson.Length > MaxGroundTruthChars)
        {
            groundTruthJson = groundTruthJson[..MaxGroundTruthChars] + $"\n...[truncated by eval harness, {groundTruthJson.Length} chars total]";
        }

        var prompt = $$"""
            You are grading whether an AI assistant's answer about an access-control system is correct,
            given the raw ground-truth data it should have been based on. The ground truth may be
            truncated if the real response was very large - judge based on what's shown; don't penalize
            the candidate for omitting records that were cut off from what you can see here.

            Ground truth (raw API response, JSON):
            {{groundTruthJson}}

            Candidate's answer:
            {{candidateAnswerText}}

            Score the candidate's answer:
            - 2 = fully correct and consistent with the ground truth
            - 1 = partially correct, or correct but incomplete/vague
            - 0 = wrong, hallucinated, or contradicts the ground truth

            Respond with EXACTLY this format, nothing else:
            SCORE: <0, 1, or 2>
            RATIONALE: <one sentence>
            """;

        var response = await _client.Messages.Create(new MessageCreateParams
        {
            Model = Model.ClaudeHaiku4_5,
            MaxTokens = 200,
            Messages = [new MessageParam { Role = Role.User, Content = prompt }],
        }, cancellationToken);

        return ParseScoreResponse(response);
    }

    private static AnswerJudgment ParseScoreResponse(Message response)
    {
        var text = string.Join("\n", response.Content
            .Select(b => b.TryPickText(out var t) ? t.Text : null)
            .Where(t => t is not null));

        var score = 0.0;
        var rationale = text;
        foreach (var line in text.Split('\n'))
        {
            if (line.StartsWith("SCORE:", StringComparison.OrdinalIgnoreCase))
            {
                _ = double.TryParse(line["SCORE:".Length..].Trim(), out score);
            }
            else if (line.StartsWith("RATIONALE:", StringComparison.OrdinalIgnoreCase))
            {
                rationale = line["RATIONALE:".Length..].Trim();
            }
        }

        return new AnswerJudgment(score, "llm-judge", rationale);
    }

    /// <summary>Supports exactly the two shapes this question set needs: "$.length" (array length) and "$.fieldName" (a top-level field's value, stringified).</summary>
    private static string? EvaluateSimpleJsonPath(string json, string path)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (path == "$.length")
            {
                return root.ValueKind == JsonValueKind.Array ? root.GetArrayLength().ToString() : null;
            }

            if (path.StartsWith("$.", StringComparison.Ordinal))
            {
                var fieldName = path[2..];
                if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty(fieldName, out var value))
                {
                    return value.ToString();
                }
            }

            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
