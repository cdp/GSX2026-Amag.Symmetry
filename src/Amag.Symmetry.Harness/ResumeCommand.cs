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
/// Fills in (question, run, arm) gaps left by a prior run that was interrupted partway (e.g. an
/// Anthropic billing failure) - re-runs only the failed Arm B/C attempts, reusing Arm A's
/// already-captured ground truth from raw/ instead of re-hitting the live AMAG system for data
/// that's already on disk. Overwrites results.csv/report.md in place with the merged set.
/// </summary>
public static class ResumeCommand
{
    public static async Task<int> RunAsync(string harnessRoot, string repoRoot, string[] args)
    {
        if (args.Length == 0 || args[0].StartsWith("--", StringComparison.Ordinal))
        {
            throw new ArgumentException("Usage: harness resume <existing-out-dir> [--questions path] [--api-base-url url] [--mcp-exe path]");
        }

        var outDir = args[0];
        var questionsPath = GetOption(args, "--questions") ?? Path.Combine(harnessRoot, "Questions", "questions.json");
        var apiBaseUrl = GetOption(args, "--api-base-url") ?? "http://localhost:5096";
        var mcpExePath = GetOption(args, "--mcp-exe") ?? Path.GetFullPath(Path.Combine(repoRoot, "src", "Amag.Symmetry.Mcp", "bin", "Debug", "net8.0", "Amag.Symmetry.Mcp.exe"));

        var csvPath = Path.Combine(outDir, "results.csv");
        var rawDir = Path.Combine(outDir, "raw");
        var existing = ResultsCsvReader.Read(csvPath, rawDir);

        var questions = JsonSerializer.Deserialize<List<Question>>(await File.ReadAllTextAsync(questionsPath), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"No questions loaded from {questionsPath}");
        var questionsById = questions.ToDictionary(q => q.Id);

        var gaps = existing
            .Where(r => (r.ArmName == "B" || r.ArmName == "C") && !r.Success)
            .Select(r => (r.QuestionId, r.ArmName, r.RunIndex))
            .ToList();

        if (gaps.Count == 0)
        {
            Console.WriteLine("No gaps found - every (question, run, arm) row in results.csv is already marked successful.");
            return 0;
        }

        Console.WriteLine($"Found {gaps.Count} gap row(s) to fill in {csvPath}.");

        using var loggerFactory = LoggerFactory.Create(b => b.AddSimpleConsole(o => o.SingleLine = true).SetMinimumLevel(LogLevel.Warning));
        var logger = loggerFactory.CreateLogger("Harness");

        var anthropicClient = new AnthropicClient();
        await using var mcpClient = await HarnessMcpClient.StartAsync(mcpExePath, apiBaseUrl, logger, CancellationToken.None);
        var mcpTools = await mcpClient.ListToolsAsync(CancellationToken.None);
        Console.WriteLine($"MCP server started, {mcpTools.Count} tools listed.");

        using var embedder = await Embedder.LoadAsync(Path.Combine(harnessRoot, "Models", "all-MiniLM-L6-v2"));
        var retriever = Retriever.Load(Store.DefaultPath(harnessRoot), embedder);

        var runnerB = new McpToolUseRunner(anthropicClient, mcpClient, retriever: null, Model.ClaudeSonnet5);
        var runnerC = new McpToolUseRunner(anthropicClient, mcpClient, retriever, Model.ClaudeSonnet5);
        var judge = new AnswerJudge(anthropicClient);

        var filled = new Dictionary<(string QuestionId, string ArmName, int RunIndex), ArmResult>();

        foreach (var (questionId, armName, runIndex) in gaps)
        {
            var question = questionsById[questionId];
            var groundTruthPath = Path.Combine(rawDir, $"{questionId}_A_run{runIndex}.txt");
            if (!File.Exists(groundTruthPath))
            {
                Console.WriteLine($"  SKIP {questionId} {armName} run{runIndex}: no Arm A ground truth at {groundTruthPath} (Arm A must have also failed that run - not handled here, re-run the full 'run' command for this gap instead).");
                continue;
            }

            var groundTruth = await File.ReadAllTextAsync(groundTruthPath);
            var runner = armName == "B" ? runnerB : runnerC;

            Console.WriteLine($"[fill] {questionId} {armName} run{runIndex}: {question.Text}");
            try
            {
                var armResult = await runner.RunAsync(question, mcpTools, CancellationToken.None);
                var toolMatch = ToolMatchScorer.Score(question.ExpectedTools, armResult.ToolsCalled);
                var judgment = await judge.ScoreAsync(question.AnswerCheckField, question.JudgeRubric, groundTruth, armResult.FinalAnswerText, CancellationToken.None);

                filled[(questionId, armName, runIndex)] = new ArmResult(questionId, armName, runIndex, true, armResult.LatencyMs, armResult.InputTokens, armResult.OutputTokens, armResult.CostUsd,
                    armResult.ToolsCalled, toolMatch, null, judgment.Score, judgment.Method, judgment.Rationale, armResult.FinalAnswerText, null);

                Console.WriteLine($"  -> {armResult.LatencyMs}ms, tools=[{string.Join(",", armResult.ToolsCalled)}], toolMatch={toolMatch}, answerScore={judgment.Score} ({judgment.Method})");
            }
            catch (Exception ex)
            {
                filled[(questionId, armName, runIndex)] = new ArmResult(questionId, armName, runIndex, false, 0, 0, 0, 0, [], 0, null, null, "n/a", null, "", ex.Message);
                Console.WriteLine($"  -> EXCEPTION: {ex.Message}");
            }
        }

        var merged = existing
            .Select(r => filled.TryGetValue((r.QuestionId, r.ArmName, r.RunIndex), out var replacement) ? replacement : r)
            .ToList();

        ResultsWriter.WriteCsv(csvPath, merged);
        ResultsWriter.WriteMarkdownReport(Path.Combine(outDir, "report.md"), merged);

        var filledOk = filled.Values.Count(r => r.Success);
        var stillFailing = merged.Count(r => (r.ArmName == "B" || r.ArmName == "C") && !r.Success);
        Console.WriteLine();
        Console.WriteLine($"Done. Filled {filledOk}/{gaps.Count} gap rows. {stillFailing} row(s) still failing.");
        Console.WriteLine($"  {csvPath}");
        Console.WriteLine($"  {Path.Combine(outDir, "report.md")}");

        return 0;
    }

    private static string? GetOption(string[] args, string name)
    {
        var idx = Array.IndexOf(args, name);
        return idx >= 0 && idx + 1 < args.Length ? args[idx + 1] : null;
    }
}
