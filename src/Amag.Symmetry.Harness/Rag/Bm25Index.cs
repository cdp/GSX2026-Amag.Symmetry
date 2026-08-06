using System.Text.RegularExpressions;

namespace Amag.Symmetry.Harness.Rag;

/// <summary>
/// Hand-rolled Okapi BM25 (k1=1.5, b=0.75) - keyword/lexical half of hybrid retrieval, no search
/// library dependency. Ported from axis-camera-mcp's bm25_index.py (which itself wraps the
/// rank_bm25 Python package) - matches rank_bm25's own IDF formula (log(1 + (N-n+0.5)/(n+0.5)),
/// the "+1 inside" variant that avoids negative IDF for very common terms).
///
/// Rebuilt in memory from stored chunk text on every load, not serialized - same rationale as the
/// Python reference: this project's corpus (3 source docs, tens of chunks) makes rebuilding
/// millisecond-scale, avoiding any index-serialization fragility.
/// </summary>
public sealed partial class Bm25Index
{
    private const double K1 = 1.5;
    private const double B = 0.75;

    [GeneratedRegex("[a-z0-9]+")]
    private static partial Regex TokenPattern();

    public static List<string> Tokenize(string text) => TokenPattern().Matches(text.ToLowerInvariant()).Select(m => m.Value).ToList();

    private readonly List<string> _chunkIds;
    private readonly List<List<string>> _tokenizedDocs;
    private readonly Dictionary<string, int> _documentFrequency;
    private readonly double _avgDocLength;
    private readonly int _documentCount;

    private Bm25Index(List<string> chunkIds, List<List<string>> tokenizedDocs)
    {
        _chunkIds = chunkIds;
        _tokenizedDocs = tokenizedDocs;
        _documentCount = tokenizedDocs.Count;
        _avgDocLength = _documentCount == 0 ? 0 : tokenizedDocs.Average(d => d.Count);

        _documentFrequency = [];
        foreach (var doc in tokenizedDocs)
        {
            foreach (var term in doc.Distinct())
            {
                _documentFrequency[term] = _documentFrequency.GetValueOrDefault(term) + 1;
            }
        }
    }

    public static Bm25Index Build(IReadOnlyList<string> chunkIds, IReadOnlyList<string> texts)
    {
        var tokenized = texts.Select(Tokenize).ToList();
        return new Bm25Index([.. chunkIds], tokenized);
    }

    private double Idf(string term)
    {
        var n = _documentFrequency.GetValueOrDefault(term);
        return Math.Log(1.0 + ((_documentCount - n + 0.5) / (n + 0.5)));
    }

    public List<(string ChunkId, double Score)> Search(string query, int topK = 20)
    {
        var queryTerms = Tokenize(query);
        var scores = new double[_documentCount];

        for (var docIdx = 0; docIdx < _documentCount; docIdx++)
        {
            var doc = _tokenizedDocs[docIdx];
            var termFrequency = doc.GroupBy(t => t).ToDictionary(g => g.Key, g => g.Count());
            var docLen = doc.Count;

            foreach (var term in queryTerms)
            {
                if (!termFrequency.TryGetValue(term, out var freq))
                {
                    continue;
                }

                var idf = Idf(term);
                scores[docIdx] += idf * (freq * (K1 + 1)) / (freq + (K1 * (1 - B + (B * docLen / _avgDocLength))));
            }
        }

        return [.. Enumerable.Range(0, _documentCount)
            .Select(i => (ChunkId: _chunkIds[i], Score: scores[i]))
            .Where(pair => pair.Score > 0)
            .OrderByDescending(pair => pair.Score)
            .Take(topK)];
    }
}
