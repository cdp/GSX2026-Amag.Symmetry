namespace Amag.Symmetry.Harness.Rag;

public sealed record Chunk(string ChunkId, string SourceId, string SourceTitle, string Text, int CharStart, int CharEnd, float[]? Embedding = null);
