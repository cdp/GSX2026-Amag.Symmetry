namespace Amag.Symmetry.Harness.Rag;

public sealed record ScoredChunk(Chunk Chunk, double FusedScore, int? Bm25Rank, int? VectorRank);

/// <summary>
/// Hybrid retrieval: BM25 (keyword) + embeddings (semantic), combined via Reciprocal Rank Fusion -
/// a standard, simple, dependency-free fusion technique. Ported from axis-camera-mcp's retriever.py.
/// </summary>
public sealed class Retriever
{
    private const int DefaultCandidateK = 20;
    private const int RrfK = 60;

    private readonly Dictionary<string, Chunk> _chunksById;
    private readonly Bm25Index _bm25Index;
    private readonly VectorIndex _vectorIndex;
    private readonly Embedder _embedder;
    private readonly string _dbPath;

    public Retriever(List<Chunk> chunks, Bm25Index bm25Index, VectorIndex vectorIndex, Embedder embedder, string dbPath)
    {
        _chunksById = chunks.ToDictionary(c => c.ChunkId);
        _bm25Index = bm25Index;
        _vectorIndex = vectorIndex;
        _embedder = embedder;
        _dbPath = dbPath;
    }

    public static Retriever Load(string dbPath, Embedder embedder)
    {
        if (!File.Exists(dbPath))
        {
            throw new InvalidOperationException($"RAG index not found at {dbPath} - run 'rag-ingest' first.");
        }

        var chunks = Store.LoadChunks(dbPath);
        var bm25Index = Bm25Index.Build([.. chunks.Select(c => c.ChunkId)], [.. chunks.Select(c => c.Text)]);
        var vectorIndex = VectorIndex.Build([.. chunks.Select(c => c.ChunkId)], [.. chunks.Select(c => c.Embedding!)]);
        return new Retriever(chunks, bm25Index, vectorIndex, embedder, dbPath);
    }

    public static Dictionary<string, double> ReciprocalRankFusion(IReadOnlyList<IReadOnlyList<string>> rankLists, int k = RrfK)
    {
        var scores = new Dictionary<string, double>();
        foreach (var rankList in rankLists)
        {
            for (var rank = 0; rank < rankList.Count; rank++)
            {
                var chunkId = rankList[rank];
                scores[chunkId] = scores.GetValueOrDefault(chunkId) + (1.0 / (k + rank));
            }
        }

        return scores;
    }

    public List<ScoredChunk> Search(string query, int topK = 5, int candidateK = DefaultCandidateK)
    {
        var bm25Results = _bm25Index.Search(query, candidateK);
        var queryEmbedding = _embedder.Embed(query);
        var vectorResults = _vectorIndex.Search(queryEmbedding, candidateK);

        var bm25RankById = bm25Results.Select((pair, i) => (pair.ChunkId, i)).ToDictionary(p => p.ChunkId, p => p.i);
        var vectorRankById = vectorResults.Select((pair, i) => (pair.ChunkId, i)).ToDictionary(p => p.ChunkId, p => p.i);

        var fused = ReciprocalRankFusion([
            [.. bm25Results.Select(p => p.ChunkId)],
            [.. vectorResults.Select(p => p.ChunkId)],
        ]);

        var rankedIds = fused.Keys.OrderByDescending(id => fused[id]).Take(topK).ToList();

        var results = rankedIds
            .Where(id => _chunksById.ContainsKey(id))
            .Select(id => new ScoredChunk(
                _chunksById[id],
                fused[id],
                bm25RankById.TryGetValue(id, out var br) ? br : null,
                vectorRankById.TryGetValue(id, out var vr) ? vr : null))
            .ToList();

        Store.RecordQuery(_dbPath, query, topK, [.. results.Select(r => r.Chunk.ChunkId)]);
        return results;
    }
}
