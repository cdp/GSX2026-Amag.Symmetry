using FastBertTokenizer;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace Amag.Symmetry.Harness.Rag;

/// <summary>
/// Local, offline sentence embedding via sentence-transformers/all-MiniLM-L6-v2 (384-dim),
/// vendored as a quantized ONNX export (Models/all-MiniLM-L6-v2/) rather than fetched at runtime -
/// matches this project's no-surprise-network-calls bias. Runs via Microsoft.ML.OnnxRuntime (CPU)
/// + FastBertTokenizer (WordPiece, loaded directly from the vendored tokenizer.json).
///
/// This model's ONNX export has no pooler_output head - only last_hidden_state per token, so mean
/// pooling (weighted by attention mask) is applied here to get the final sentence vector, matching
/// sentence-transformers' own default pooling for this model. Validated live before use: semantically
/// related sentences scored ~0.63 cosine similarity, unrelated ones ~0.0.
/// </summary>
public sealed class Embedder : IDisposable
{
    private readonly InferenceSession _session;
    private readonly BertTokenizer _tokenizer;

    private Embedder(InferenceSession session, BertTokenizer tokenizer)
    {
        _session = session;
        _tokenizer = tokenizer;
    }

    public static async Task<Embedder> LoadAsync(string modelDir)
    {
        var session = new InferenceSession(Path.Combine(modelDir, "model_quantized.onnx"));
        var tokenizer = new BertTokenizer();
        await tokenizer.LoadTokenizerJsonAsync(Path.Combine(modelDir, "tokenizer.json"));
        return new Embedder(session, tokenizer);
    }

    public float[] Embed(string text)
    {
        var (inputIds, attentionMask, tokenTypeIds) = _tokenizer.Encode(text);
        var len = inputIds.Length;
        var maskArr = attentionMask.ToArray();

        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", new DenseTensor<long>(inputIds.ToArray(), [1, len])),
            NamedOnnxValue.CreateFromTensor("attention_mask", new DenseTensor<long>(maskArr, [1, len])),
            NamedOnnxValue.CreateFromTensor("token_type_ids", new DenseTensor<long>(tokenTypeIds.ToArray(), [1, len])),
        };

        using var results = _session.Run(inputs);
        var lastHiddenState = results.First(r => r.Name == "last_hidden_state").AsTensor<float>();
        var dim = lastHiddenState.Dimensions[2];
        var pooled = new float[dim];
        float maskSum = 0;

        for (var t = 0; t < len; t++)
        {
            var m = maskArr[t];
            maskSum += m;
            for (var d = 0; d < dim; d++)
            {
                pooled[d] += lastHiddenState[0, t, d] * m;
            }
        }

        for (var d = 0; d < dim; d++)
        {
            pooled[d] /= maskSum;
        }

        return pooled;
    }

    public void Dispose() => _session.Dispose();
}
