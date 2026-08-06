using System.Text.RegularExpressions;

namespace Amag.Symmetry.Harness.Rag;

/// <summary>
/// Builds the RAG index from this project's own docs - README.md, docs/ROADMAP.md,
/// docs/live-verification-checklist.md - never the MCP tools' [Description] attributes (those are
/// already sent to the LLM on every tools/list call regardless of arm; duplicating them here would
/// waste retrieval budget on content the model already has).
///
/// On-demand only (the `rag-ingest` subcommand), never rebuilt automatically on a normal `run` -
/// keeps eval runs fast and deterministic. Re-run after editing any of the 3 source docs.
/// </summary>
public static partial class Ingest
{
    [GeneratedRegex(@"^(#{2,3})\s+(.+)$", RegexOptions.Multiline)]
    private static partial Regex HeaderPattern();

    [GeneratedRegex(@"^\|(?!-)(.+)\|\s*$", RegexOptions.Multiline)]
    private static partial Regex TableRowPattern();

    public static async Task RunAsync(string repoRoot, string harnessRoot)
    {
        var embedder = await Embedder.LoadAsync(Path.Combine(harnessRoot, "Models", "all-MiniLM-L6-v2"));
        var allChunks = new List<Chunk>();

        var readmePath = Path.Combine(repoRoot, "README.md");
        var roadmapPath = Path.Combine(repoRoot, "docs", "ROADMAP.md");
        var checklistPath = Path.Combine(repoRoot, "docs", "live-verification-checklist.md");

        allChunks.AddRange(ChunkMarkdownByHeaders(await File.ReadAllTextAsync(readmePath), "README.md", "README.md"));
        allChunks.AddRange(ChunkMarkdownByHeaders(await File.ReadAllTextAsync(roadmapPath), "ROADMAP.md", "docs/ROADMAP.md"));
        allChunks.AddRange(ChunkChecklistTable(await File.ReadAllTextAsync(checklistPath), "live-verification-checklist.md"));

        Console.WriteLine($"Chunked {allChunks.Count} chunks from 3 source documents.");

        var embedded = new List<Chunk>(allChunks.Count);
        foreach (var chunk in allChunks)
        {
            var vector = embedder.Embed(chunk.Text);
            embedded.Add(chunk with { Embedding = vector });
        }

        var dbPath = Store.DefaultPath(harnessRoot);
        Store.Initialize(dbPath);
        Store.SaveChunks(dbPath, embedded);

        Console.WriteLine($"Saved {embedded.Count} embedded chunks to {dbPath}.");
        foreach (var group in embedded.GroupBy(c => c.SourceId))
        {
            Console.WriteLine($"  {group.Key}: {group.Count()} chunks");
        }
    }

    /// <summary>
    /// Splits on ## / ### headers first, so each section (e.g. one incident writeup) stays
    /// grouped before the paragraph-greedy packer runs on it - prevents a header-scoped section
    /// from bleeding into its neighbor's chunk.
    /// </summary>
    private static List<Chunk> ChunkMarkdownByHeaders(string text, string sourceId, string sourceTitle)
    {
        var matches = HeaderPattern().Matches(text);
        var sections = new List<(string Header, string Body)>();

        if (matches.Count == 0)
        {
            sections.Add((sourceTitle, text));
        }
        else
        {
            if (matches[0].Index > 0)
            {
                sections.Add((sourceTitle, text[..matches[0].Index]));
            }

            for (var i = 0; i < matches.Count; i++)
            {
                var start = matches[i].Index;
                var end = i + 1 < matches.Count ? matches[i + 1].Index : text.Length;
                sections.Add((matches[i].Groups[2].Value.Trim(), text[start..end]));
            }
        }

        var chunks = new List<Chunk>();
        var offset = 0;
        foreach (var (header, body) in sections)
        {
            var sectionChunks = Chunker.ChunkText(body, sourceId, $"{sourceTitle} — {header}");
            foreach (var c in sectionChunks)
            {
                var start = c.CharStart + offset;
                var end = c.CharEnd + offset;
                // Regenerate the ID from the true document-relative offsets - Chunker's own ID
                // was only collision-free within this one section's local 0-based offset space
                // (confirmed live: different sections independently producing local chunk 0-950
                // collided on the same chunk_id before this fix).
                chunks.Add(c with { CharStart = start, CharEnd = end, ChunkId = Chunker.MakeChunkId(sourceId, start, end) });
            }

            offset += body.Length;
        }

        return chunks;
    }

    /// <summary>
    /// Converts each row of the checklist's pipe-delimited table into a synthesized sentence
    /// before chunking - a raw table row embeds and BM25-matches poorly, a sentence doesn't.
    /// </summary>
    private static List<Chunk> ChunkChecklistTable(string text, string sourceId)
    {
        var rows = TableRowPattern().Matches(text)
            .Select(m => m.Groups[1].Value.Split('|').Select(c => c.Trim()).ToArray())
            .Where(cols => cols.Length >= 6 && cols[0] != "Method" && !cols[0].StartsWith("---"))
            .ToList();

        var sentences = rows.Select(cols =>
            $"{cols[0]} ({cols[1]}, {cols[2]}): {cols[3]} — last verified {cols[4]} — {cols[5]}");

        // Group sentences into paragraph-sized blocks (blank-line separated) so the greedy packer
        // can combine several short rows into one chunk instead of one chunk per row.
        var combinedText = string.Join("\n\n", sentences);
        return Chunker.ChunkText(combinedText, sourceId, "live-verification-checklist.md");
    }
}
