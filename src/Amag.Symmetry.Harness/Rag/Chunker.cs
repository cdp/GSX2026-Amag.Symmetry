using System.Security.Cryptography;
using System.Text;

namespace Amag.Symmetry.Harness.Rag;

/// <summary>
/// Splits extracted text into overlapping, retrieval-sized chunks. Ported from
/// axis-camera-mcp's axis_camera_mcp/rag/chunker.py (paragraph-aware greedy packing, not a
/// fixed-size sliding window, so boundaries fall between paragraphs rather than mid-sentence).
///
/// Defaults bumped from the Python reference's 700/100 to 1000/150 - several incident
/// paragraphs in this project's docs/ROADMAP.md run 400-600 words, and would fragment mid-incident
/// (losing the retrieval signal) at the smaller size.
/// </summary>
public static class Chunker
{
    public const int DefaultChunkSize = 1000;
    public const int DefaultOverlap = 150;

    public static List<Chunk> ChunkText(string text, string sourceId, string sourceTitle, int chunkSize = DefaultChunkSize, int overlap = DefaultOverlap)
    {
        var paragraphs = text.Split("\n\n").Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
        if (paragraphs.Count == 0)
        {
            return [];
        }

        var chunks = new List<Chunk>();
        var currentParts = new List<string>();
        var currentLen = 0;
        var pos = 0;

        int Flush(int startPos)
        {
            if (currentParts.Count == 0)
            {
                return startPos;
            }

            var chunkStr = string.Join("\n\n", currentParts);
            var endPos = startPos + chunkStr.Length;
            chunks.Add(new Chunk(MakeChunkId(sourceId, startPos, endPos), sourceId, sourceTitle, chunkStr, startPos, endPos));
            currentParts = [];
            currentLen = 0;
            return endPos;
        }

        foreach (var paragraph in paragraphs)
        {
            if (paragraph.Length > chunkSize)
            {
                pos = Flush(pos);
                var start = 0;
                while (start < paragraph.Length)
                {
                    var end = Math.Min(start + chunkSize, paragraph.Length);
                    var piece = paragraph[start..end];
                    chunks.Add(new Chunk(MakeChunkId(sourceId, pos, pos + piece.Length), sourceId, sourceTitle, piece, pos, pos + piece.Length));
                    pos += piece.Length;
                    if (end == paragraph.Length)
                    {
                        break;
                    }

                    start = end - overlap;
                }

                continue;
            }

            var candidateLen = currentLen + (currentParts.Count > 0 ? 2 : 0) + paragraph.Length;
            if (currentParts.Count > 0 && candidateLen > chunkSize)
            {
                var prevTail = overlap > 0 ? TailOf(currentParts[^1], overlap) : "";
                pos = Flush(pos);
                currentParts = prevTail.Length > 0 ? [prevTail] : [];
                currentLen = prevTail.Length;
            }

            currentParts.Add(paragraph);
            currentLen += (currentParts.Count > 1 ? 2 : 0) + paragraph.Length;
        }

        Flush(pos);
        return chunks;
    }

    private static string TailOf(string s, int overlap) => overlap >= s.Length ? s : s[^overlap..];

    /// <summary>
    /// Public so callers who re-chunk sub-sections independently (e.g. per markdown header, each
    /// restarting its own char offset from 0) can regenerate a collision-free ID once the true
    /// document-relative char_start/char_end are known - the ID this class assigns internally is
    /// only correct within a single ChunkText call's own offset space.
    /// </summary>
    public static string MakeChunkId(string sourceId, int charStart, int charEnd)
    {
        var bytes = SHA1.HashData(Encoding.UTF8.GetBytes($"{sourceId}:{charStart}:{charEnd}"));
        return Convert.ToHexString(bytes).ToLowerInvariant()[..16];
    }
}
