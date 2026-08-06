using System.Globalization;
using System.Text;
using Amag.Symmetry.Harness.Models;

namespace Amag.Symmetry.Harness.Reporting;

public static class ResultsWriter
{
    // Some ground-truth payloads (e.g. Arm A hitting /api/system/info, which bundles 10 SOAP
    // calls into one response) run well past 100KB - large enough to break basic CSV tooling
    // (confirmed live: Python's csv module's default 128KB field-size limit). CSV cells are
    // truncated for spreadsheet-friendliness; the untruncated text always goes to raw/ instead.
    private const int MaxCsvFieldLength = 2000;

    public static void WriteCsv(string path, IReadOnlyList<ArmResult> results)
    {
        var rawDir = Path.Combine(Path.GetDirectoryName(path)!, "raw");
        Directory.CreateDirectory(rawDir);

        var sb = new StringBuilder();
        sb.AppendLine("QuestionId,Arm,RunIndex,Success,LatencyMs,InputTokens,OutputTokens,CostUsd,ToolsCalled,ToolMatchScore,ParamMatchScore,AnswerScore,AnswerMethod,ErrorMessage,FinalAnswerText");
        foreach (var r in results)
        {
            if (r.FinalAnswerText.Length > 0)
            {
                File.WriteAllText(Path.Combine(rawDir, $"{r.QuestionId}_{r.ArmName}_run{r.RunIndex}.txt"), r.FinalAnswerText);
            }

            sb.AppendLine(string.Join(",",
                Csv(r.QuestionId), Csv(r.ArmName), r.RunIndex, r.Success, r.LatencyMs, r.InputTokens, r.OutputTokens,
                r.CostUsd.ToString("F6", CultureInfo.InvariantCulture), Csv(string.Join(";", r.ToolsCalled)),
                r.ToolMatchScore.ToString("F2", CultureInfo.InvariantCulture),
                r.ParamMatchScore?.ToString("F2", CultureInfo.InvariantCulture) ?? "",
                r.AnswerScore?.ToString("F2", CultureInfo.InvariantCulture) ?? "",
                Csv(r.AnswerMethod), Csv(r.ErrorMessage ?? ""), Csv(Truncate(r.FinalAnswerText))));
        }

        File.WriteAllText(path, sb.ToString());
    }

    private static string Truncate(string text) => text.Length > MaxCsvFieldLength
        ? text[..MaxCsvFieldLength] + $"...[truncated, {text.Length} chars total - see raw/ folder]"
        : text;

    private static string Csv(string value) => value.Contains(',') || value.Contains('"') || value.Contains('\n')
        ? "\"" + value.Replace("\"", "\"\"") + "\""
        : value;

    public static void WriteMarkdownReport(string path, IReadOnlyList<ArmResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Amag.Symmetry.Harness results");
        sb.AppendLine();
        sb.AppendLine($"Generated {DateTime.UtcNow:O} UTC. {results.Select(r => r.QuestionId).Distinct().Count()} questions x {results.Select(r => r.RunIndex).Distinct().Count()} runs x {results.Select(r => r.ArmName).Distinct().Count()} arms = {results.Count} rows.");
        sb.AppendLine();

        sb.AppendLine("## Per-arm summary (mean ± stdev across successful runs, where applicable)");
        sb.AppendLine();
        sb.AppendLine("| Arm | Runs (ok/total) | Avg latency (ms) | Total cost (USD) | Tool-match % | Avg answer score |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var arm in results.Select(r => r.ArmName).Distinct())
        {
            var armResults = results.Where(r => r.ArmName == arm).ToList();
            // Failed rows (e.g. an API billing/rate-limit error mid-run) log LatencyMs=0 and
            // ToolMatchScore=0 with no real measurement - folding them into these averages
            // silently drags every number toward zero instead of surfacing the failure. Only
            // successful rows go into latency/cost/tool-match; AnswerScore is unaffected since
            // it was already nullable-filtered (failed rows carry no score).
            var ok = armResults.Where(r => r.Success).ToList();
            var avgLatency = ok.Count > 0 ? ok.Average(r => r.LatencyMs) : 0;
            var stdLatency = StdDev(ok.Select(r => (double)r.LatencyMs));
            var totalCost = ok.Sum(r => r.CostUsd);
            var toolMatchPct = ok.Count > 0 ? ok.Average(r => r.ToolMatchScore) * 100 : 0;
            var scored = armResults.Where(r => r.AnswerScore.HasValue).ToList();
            var avgAnswer = scored.Count > 0 ? scored.Average(r => r.AnswerScore!.Value) : (double?)null;
            sb.AppendLine($"| {arm} | {ok.Count}/{armResults.Count} | {avgLatency:F0} ± {stdLatency:F0} | {totalCost:F4} | {toolMatchPct:F0}% | {(avgAnswer.HasValue ? avgAnswer.Value.ToString("F2") : "n/a")} |");
        }

        sb.AppendLine();
        sb.AppendLine("## Per-question comparison (mean across successful runs)");
        sb.AppendLine();
        sb.AppendLine("| Question | Arm | Runs (ok/total) | Avg latency (ms) | Avg cost (USD) | Tool-match | Avg answer score |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var question in results.Select(r => r.QuestionId).Distinct())
        {
            foreach (var arm in results.Select(r => r.ArmName).Distinct())
            {
                var rows = results.Where(r => r.QuestionId == question && r.ArmName == arm).ToList();
                if (rows.Count == 0)
                {
                    continue;
                }

                var ok = rows.Where(r => r.Success).ToList();
                var avgLatency = ok.Count > 0 ? ok.Average(r => r.LatencyMs) : 0;
                var avgCost = ok.Count > 0 ? ok.Average(r => r.CostUsd) : 0;
                var toolMatch = ok.Count > 0 ? ok.Average(r => r.ToolMatchScore) : 0;
                var scored = rows.Where(r => r.AnswerScore.HasValue).ToList();
                var avgAnswer = scored.Count > 0 ? scored.Average(r => r.AnswerScore!.Value) : (double?)null;
                sb.AppendLine($"| {question} | {arm} | {ok.Count}/{rows.Count} | {avgLatency:F0} | {avgCost:F4} | {toolMatch:F1} | {(avgAnswer.HasValue ? avgAnswer.Value.ToString("F2") : "n/a")} |");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## Where RAG (Arm C) beat no-RAG (Arm B) on answer quality");
        sb.AppendLine();
        AppendComparisonCallout(sb, results, cBetter: true);
        sb.AppendLine();
        sb.AppendLine("## Where no-RAG (Arm B) beat RAG (Arm C) on answer quality");
        sb.AppendLine();
        AppendComparisonCallout(sb, results, cBetter: false);

        File.WriteAllText(path, sb.ToString());
    }

    private static void AppendComparisonCallout(StringBuilder sb, IReadOnlyList<ArmResult> results, bool cBetter)
    {
        var any = false;
        foreach (var question in results.Select(r => r.QuestionId).Distinct())
        {
            var bAvg = results.Where(r => r.QuestionId == question && r.ArmName == "B" && r.AnswerScore.HasValue).Select(r => r.AnswerScore!.Value).DefaultIfEmpty(-1).Average();
            var cAvg = results.Where(r => r.QuestionId == question && r.ArmName == "C" && r.AnswerScore.HasValue).Select(r => r.AnswerScore!.Value).DefaultIfEmpty(-1).Average();
            if (bAvg < 0 || cAvg < 0)
            {
                continue;
            }

            if ((cBetter && cAvg > bAvg) || (!cBetter && bAvg > cAvg))
            {
                sb.AppendLine($"- **{question}**: B={bAvg:F2}, C={cAvg:F2}");
                any = true;
            }
        }

        if (!any)
        {
            sb.AppendLine("_(none)_");
        }
    }

    private static double StdDev(IEnumerable<double> values)
    {
        var list = values.ToList();
        if (list.Count < 2)
        {
            return 0;
        }

        var mean = list.Average();
        var sumSq = list.Sum(v => (v - mean) * (v - mean));
        return Math.Sqrt(sumSq / (list.Count - 1));
    }
}
