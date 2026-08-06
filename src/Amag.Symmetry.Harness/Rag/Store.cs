using Microsoft.Data.Sqlite;

namespace Amag.Symmetry.Harness.Rag;

/// <summary>
/// Reads/writes the chunk corpus (text + embedding) to a single SQLite database - the source of
/// truth both ingestion (writes) and the retriever (reads, to rebuild BM25 and pair with vectors)
/// work from. One file, not the Python reference's chunks.jsonl + vectors.npz split - simpler to
/// inspect/regenerate, and C# has no numpy-.npz-equivalent convention to match anyway.
/// </summary>
public static class Store
{
    public static string DefaultPath(string harnessRoot) => Path.Combine(harnessRoot, "data", "rag.db");

    public static void Initialize(string dbPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        using var connection = new SqliteConnection($"Data Source={dbPath}");
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS chunks (
              chunk_id TEXT PRIMARY KEY,
              source_id TEXT NOT NULL,
              source_title TEXT NOT NULL,
              text TEXT NOT NULL,
              char_start INTEGER NOT NULL,
              char_end INTEGER NOT NULL,
              embedding BLOB NOT NULL
            );

            CREATE TABLE IF NOT EXISTS ingestion_runs (
              id INTEGER PRIMARY KEY,
              timestamp_utc TEXT NOT NULL,
              chunk_count INTEGER NOT NULL,
              source_count INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS queries (
              id INTEGER PRIMARY KEY,
              timestamp_utc TEXT NOT NULL,
              query_text TEXT NOT NULL,
              top_k INTEGER NOT NULL,
              result_chunk_ids TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public static void SaveChunks(string dbPath, IReadOnlyList<Chunk> chunks)
    {
        using var connection = new SqliteConnection($"Data Source={dbPath}");
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using (var clearCmd = connection.CreateCommand())
        {
            clearCmd.Transaction = transaction;
            clearCmd.CommandText = "DELETE FROM chunks;";
            clearCmd.ExecuteNonQuery();
        }

        using (var insertCmd = connection.CreateCommand())
        {
            insertCmd.Transaction = transaction;
            insertCmd.CommandText = """
                INSERT INTO chunks (chunk_id, source_id, source_title, text, char_start, char_end, embedding)
                VALUES ($id, $sourceId, $sourceTitle, $text, $start, $end, $embedding);
                """;
            var id = insertCmd.CreateParameter(); id.ParameterName = "$id"; insertCmd.Parameters.Add(id);
            var sourceId = insertCmd.CreateParameter(); sourceId.ParameterName = "$sourceId"; insertCmd.Parameters.Add(sourceId);
            var sourceTitle = insertCmd.CreateParameter(); sourceTitle.ParameterName = "$sourceTitle"; insertCmd.Parameters.Add(sourceTitle);
            var text = insertCmd.CreateParameter(); text.ParameterName = "$text"; insertCmd.Parameters.Add(text);
            var start = insertCmd.CreateParameter(); start.ParameterName = "$start"; insertCmd.Parameters.Add(start);
            var end = insertCmd.CreateParameter(); end.ParameterName = "$end"; insertCmd.Parameters.Add(end);
            var embedding = insertCmd.CreateParameter(); embedding.ParameterName = "$embedding"; insertCmd.Parameters.Add(embedding);

            foreach (var chunk in chunks)
            {
                id.Value = chunk.ChunkId;
                sourceId.Value = chunk.SourceId;
                sourceTitle.Value = chunk.SourceTitle;
                text.Value = chunk.Text;
                start.Value = chunk.CharStart;
                end.Value = chunk.CharEnd;
                embedding.Value = EmbeddingToBytes(chunk.Embedding ?? throw new InvalidOperationException($"Chunk {chunk.ChunkId} has no embedding"));
                insertCmd.ExecuteNonQuery();
            }
        }

        using (var runCmd = connection.CreateCommand())
        {
            runCmd.Transaction = transaction;
            runCmd.CommandText = "INSERT INTO ingestion_runs (timestamp_utc, chunk_count, source_count) VALUES ($ts, $count, $sources);";
            runCmd.Parameters.AddWithValue("$ts", DateTime.UtcNow.ToString("O"));
            runCmd.Parameters.AddWithValue("$count", chunks.Count);
            runCmd.Parameters.AddWithValue("$sources", chunks.Select(c => c.SourceId).Distinct().Count());
            runCmd.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public static List<Chunk> LoadChunks(string dbPath)
    {
        using var connection = new SqliteConnection($"Data Source={dbPath}");
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT chunk_id, source_id, source_title, text, char_start, char_end, embedding FROM chunks;";
        using var reader = cmd.ExecuteReader();
        var chunks = new List<Chunk>();
        while (reader.Read())
        {
            var embeddingBytes = (byte[])reader["embedding"];
            chunks.Add(new Chunk(
                (string)reader["chunk_id"],
                (string)reader["source_id"],
                (string)reader["source_title"],
                (string)reader["text"],
                Convert.ToInt32(reader["char_start"]),
                Convert.ToInt32(reader["char_end"]),
                BytesToEmbedding(embeddingBytes)));
        }

        return chunks;
    }

    public static void RecordQuery(string dbPath, string queryText, int topK, IReadOnlyList<string> resultChunkIds)
    {
        using var connection = new SqliteConnection($"Data Source={dbPath}");
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO queries (timestamp_utc, query_text, top_k, result_chunk_ids) VALUES ($ts, $q, $k, $ids);";
        cmd.Parameters.AddWithValue("$ts", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("$q", queryText);
        cmd.Parameters.AddWithValue("$k", topK);
        cmd.Parameters.AddWithValue("$ids", string.Join(",", resultChunkIds));
        cmd.ExecuteNonQuery();
    }

    private static byte[] EmbeddingToBytes(float[] embedding)
    {
        var bytes = new byte[embedding.Length * sizeof(float)];
        Buffer.BlockCopy(embedding, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static float[] BytesToEmbedding(byte[] bytes)
    {
        var floats = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, floats, 0, bytes.Length);
        return floats;
    }
}
