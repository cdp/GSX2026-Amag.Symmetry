using System.Globalization;
using Amag.Symmetry.Harness.Models;

namespace Amag.Symmetry.Harness.Reporting;

/// <summary>
/// Reads back the CSV written by <see cref="ResultsWriter.WriteCsv"/>. FinalAnswerText comes
/// back truncated (the CSV cell itself is capped) UNLESS a rawDir is supplied - in which case
/// the untruncated text is read from raw/{Question}_{Arm}_run{N}.txt when present, since that's
/// the only place the full text survives. This matters beyond just display: if a caller (e.g.
/// ResumeCommand) later re-serializes these rows via WriteCsv, WriteCsv writes FinalAnswerText
/// straight back to raw/ - without rawDir here, that would silently clobber the original
/// full-length raw files with the truncated CSV text on every "resume"/"merge" pass. Confirmed
/// live: this happened on the first resume run before this fix, truncating raw/ ground-truth
/// files for every question whose answer exceeded 2000 chars.
/// </summary>
public static class ResultsCsvReader
{
    public static List<ArmResult> Read(string path, string? rawDir = null)
    {
        var rows = ParseCsvRows(File.ReadAllText(path));
        var results = new List<ArmResult>(rows.Count - 1);
        for (var i = 1; i < rows.Count; i++)
        {
            var fields = rows[i];
            if (fields.Count == 1 && fields[0].Length == 0)
            {
                continue;
            }

            var questionId = fields[0];
            var armName = fields[1];
            var runIndex = int.Parse(fields[2], CultureInfo.InvariantCulture);
            var finalAnswerText = fields[14];
            if (rawDir is not null)
            {
                var rawPath = Path.Combine(rawDir, $"{questionId}_{armName}_run{runIndex}.txt");
                if (File.Exists(rawPath))
                {
                    finalAnswerText = File.ReadAllText(rawPath);
                }
            }

            results.Add(new ArmResult(
                QuestionId: questionId,
                ArmName: armName,
                RunIndex: runIndex,
                Success: bool.Parse(fields[3]),
                LatencyMs: long.Parse(fields[4], CultureInfo.InvariantCulture),
                InputTokens: long.Parse(fields[5], CultureInfo.InvariantCulture),
                OutputTokens: long.Parse(fields[6], CultureInfo.InvariantCulture),
                CostUsd: double.Parse(fields[7], CultureInfo.InvariantCulture),
                ToolsCalled: fields[8].Length > 0 ? fields[8].Split(';').ToList() : [],
                ToolMatchScore: double.Parse(fields[9], CultureInfo.InvariantCulture),
                ParamMatchScore: fields[10].Length > 0 ? double.Parse(fields[10], CultureInfo.InvariantCulture) : null,
                AnswerScore: fields[11].Length > 0 ? double.Parse(fields[11], CultureInfo.InvariantCulture) : null,
                AnswerMethod: fields[12],
                JudgeRationale: null,
                FinalAnswerText: finalAnswerText,
                ErrorMessage: fields[13].Length > 0 ? fields[13] : null));
        }

        return results;
    }

    /// <summary>Full-content RFC4180-style parser (not line-by-line): quoted fields may contain
    /// literal newlines, which <see cref="ResultsWriter"/> writes verbatim inside quotes for
    /// FinalAnswerText - splitting on File.ReadAllLines first would corrupt those rows.</summary>
    private static List<List<string>> ParseCsvRows(string content)
    {
        var rows = new List<List<string>>();
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < content.Length; i++)
        {
            var c = content[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < content.Length && content[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else if (c == '\r')
            {
                // skip - normalize CRLF
            }
            else if (c == '\n')
            {
                fields.Add(current.ToString());
                current.Clear();
                rows.Add(fields);
                fields = [];
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0 || fields.Count > 0)
        {
            fields.Add(current.ToString());
            rows.Add(fields);
        }

        return rows;
    }
}
