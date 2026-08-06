using Amag.Symmetry.Harness;
using Amag.Symmetry.Harness.Models;
using Amag.Symmetry.Harness.Rag;
using Amag.Symmetry.Harness.Reporting;

var harnessRoot = FindHarnessRoot();
var repoRoot = Path.GetFullPath(Path.Combine(harnessRoot, "..", ".."));

if (args.Length == 0)
{
    Console.WriteLine("Usage: harness <rag-ingest|rag-query|run|resume|report|merge> [options]");
    return 1;
}

switch (args[0])
{
    case "rag-ingest":
        await Ingest.RunAsync(repoRoot, harnessRoot);
        return 0;

    case "rag-query":
        {
            var query = string.Join(" ", args.Skip(1));
            var embedder = await Embedder.LoadAsync(Path.Combine(harnessRoot, "Models", "all-MiniLM-L6-v2"));
            var retriever = Retriever.Load(Store.DefaultPath(harnessRoot), embedder);
            var results = retriever.Search(query, topK: 5);
            Console.WriteLine($"Query: \"{query}\"");
            foreach (var r in results)
            {
                Console.WriteLine($"--- score={r.FusedScore:F4} bm25Rank={r.Bm25Rank} vecRank={r.VectorRank} source={r.Chunk.SourceTitle} ---");
                Console.WriteLine(r.Chunk.Text.Length > 300 ? r.Chunk.Text[..300] + "..." : r.Chunk.Text);
                Console.WriteLine();
            }

            return 0;
        }

    case "run":
        return await RunCommand.RunAsync(harnessRoot, repoRoot, args[1..]);

    case "resume":
        return await ResumeCommand.RunAsync(harnessRoot, repoRoot, args[1..]);

    case "report":
        {
            // Regenerates report.md from an already-captured results.csv, without re-running
            // any (costly, live-system) arms - useful after a ResultsWriter aggregation fix,
            // or after a run was interrupted partway (e.g. an API billing failure) and the CSV
            // already has everything needed.
            var csvPath = args.Length > 1 ? args[1] : throw new ArgumentException("Usage: harness report <path-to-results.csv>");
            var results = ResultsCsvReader.Read(csvPath);
            var reportPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(csvPath))!, "report.md");
            ResultsWriter.WriteMarkdownReport(reportPath, results);
            Console.WriteLine($"Regenerated {reportPath} from {results.Count} rows in {csvPath}.");
            return 0;
        }

    case "drop":
        {
            // Usage: harness drop <out-dir> <comma-separated-question-ids>
            // Removes rows for the given question IDs entirely - for a question that turns out
            // to be structurally invalid (e.g. Q03 asked about device categories this AMAG
            // integration was never wired up to support) rather than one that just needs a
            // fresh re-run.
            if (args.Length < 3)
            {
                throw new ArgumentException("Usage: harness drop <out-dir> <comma-separated-question-ids>");
            }

            var dropDir = args[1];
            var dropIds = args[2].Split(',').ToHashSet();
            var dropResults = ResultsCsvReader.Read(Path.Combine(dropDir, "results.csv"), Path.Combine(dropDir, "raw"));
            var kept = dropResults.Where(r => !dropIds.Contains(r.QuestionId)).ToList();
            ResultsWriter.WriteCsv(Path.Combine(dropDir, "results.csv"), kept);
            ResultsWriter.WriteMarkdownReport(Path.Combine(dropDir, "report.md"), kept);
            Console.WriteLine($"Dropped {dropResults.Count - kept.Count} row(s) for [{string.Join(",", dropIds)}] from {dropDir}. {kept.Count} rows remain.");
            return 0;
        }

    case "merge":
        {
            // Replaces all rows for the given question IDs in a base results set with the rows
            // for those same question IDs from an overlay results set - e.g. after re-running a
            // subset of questions under fixed settings (a bumped MaxTokens, say) in a separate
            // output dir, splice just those questions' fresh rows back into the main dataset
            // without re-running everything else. Both sides are read with their own rawDir so
            // FinalAnswerText stays full-length; ResultsWriter.WriteCsv below then re-derives
            // base/raw/*.txt correctly for the merged set.
            if (args.Length < 4)
            {
                throw new ArgumentException("Usage: harness merge <base-out-dir> <overlay-out-dir> <comma-separated-question-ids>");
            }

            var baseDir = args[1];
            var overlayDir = args[2];
            var questionIds = args[3].Split(',').ToHashSet();

            var baseResults = ResultsCsvReader.Read(Path.Combine(baseDir, "results.csv"), Path.Combine(baseDir, "raw"));
            var overlayResults = ResultsCsvReader.Read(Path.Combine(overlayDir, "results.csv"), Path.Combine(overlayDir, "raw"));

            var replaced = overlayResults.Where(r => questionIds.Contains(r.QuestionId)).ToList();
            var merged = baseResults.Where(r => !questionIds.Contains(r.QuestionId)).Concat(replaced).ToList();

            ResultsWriter.WriteCsv(Path.Combine(baseDir, "results.csv"), merged);
            ResultsWriter.WriteMarkdownReport(Path.Combine(baseDir, "report.md"), merged);
            Console.WriteLine($"Merged {replaced.Count} row(s) for [{string.Join(",", questionIds)}] from {overlayDir} into {baseDir}. {merged.Count} total rows.");
            return 0;
        }

    default:
        Console.WriteLine($"Unknown command '{args[0]}'. Usage: harness <rag-ingest|rag-query|run|resume|report|merge> [options]");
        return 1;
}

// Walks up from the running exe's location to find the Amag.Symmetry.Harness project directory
// (identified by the presence of Models/ and Questions/), so this works whether launched via
// `dotnet run` (bin/Debug/net8.0/) or a published single-folder build.
static string FindHarnessRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "Models")) && dir.Name == "Amag.Symmetry.Harness")
        {
            return dir.FullName;
        }

        dir = dir.Parent;
    }

    throw new InvalidOperationException("Could not locate the Amag.Symmetry.Harness project root by walking up from " + AppContext.BaseDirectory);
}
