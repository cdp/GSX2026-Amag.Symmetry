namespace Amag.Symmetry.Harness.Rag;

/// <summary>
/// Dense/semantic half of hybrid retrieval - brute-force cosine search, no vector database.
/// Ported from axis-camera-mcp's vector_index.py: this project's corpus (tens of chunks) makes
/// brute-force search microseconds-scale, so there's no real similarity-search problem to
/// outsource. Vectors are L2-normalized on build so a plain dot product equals cosine similarity.
/// </summary>
public sealed class VectorIndex
{
    private readonly List<string> _chunkIds;
    private readonly List<float[]> _vectors;

    private VectorIndex(List<string> chunkIds, List<float[]> vectors)
    {
        _chunkIds = chunkIds;
        _vectors = vectors;
    }

    public static VectorIndex Build(IReadOnlyList<string> chunkIds, IReadOnlyList<float[]> embeddings)
    {
        return new VectorIndex([.. chunkIds], [.. embeddings.Select(Normalize)]);
    }

    private static float[] Normalize(float[] v)
    {
        var norm = MathF.Sqrt(v.Sum(x => x * x));
        if (norm == 0)
        {
            return v;
        }

        return [.. v.Select(x => x / norm)];
    }

    public List<(string ChunkId, float Score)> Search(float[] queryEmbedding, int topK = 20)
    {
        var query = Normalize(queryEmbedding);
        return [.. Enumerable.Range(0, _chunkIds.Count)
            .Select(i => (ChunkId: _chunkIds[i], Score: Dot(_vectors[i], query)))
            .OrderByDescending(pair => pair.Score)
            .Take(topK)];
    }

    private static float Dot(float[] a, float[] b)
    {
        float sum = 0;
        for (var i = 0; i < a.Length; i++)
        {
            sum += a[i] * b[i];
        }

        return sum;
    }
}
