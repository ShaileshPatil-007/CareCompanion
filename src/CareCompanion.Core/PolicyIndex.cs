using System.Text;
using Microsoft.Extensions.AI;

namespace CareCompanion.Core;

public sealed class PolicyIndex(IEmbeddingGenerator<string, Embedding<float>> embedder)
{
    private readonly List<PolicyChunk> _chunks = [];

    public async Task BuildAsync(string policyFolder)
    {
        foreach (var file in Directory.EnumerateFiles(policyFolder))
        {
            var text = (await File.ReadAllTextAsync(file)).Replace("\r\n", "\n");
            var i = 0;
            foreach (var chunk in Chunk(text, maxChars: 1200))
            {
                _chunks.Add(new PolicyChunk
                {
                    Id = $"{Path.GetFileName(file)}#{i++}",
                    Source = Path.GetFileName(file),
                    Text = chunk,
                    Embedding = await embedder.GenerateVectorAsync(chunk)
                });
            }
            Console.WriteLine($"Indexed {Path.GetFileName(file)} ({i} chunks)");
        }
    }

    // Cosine similarity over all chunks: fine for a handful of documents.
    public async Task<List<PolicyChunk>> SearchAsync(string query, int top = 3)
    {
        var vector = await embedder.GenerateVectorAsync(query);
        return _chunks
            .Select(c => (Chunk: c, Score: Cosine(c.Embedding.Span, vector.Span)))
            .OrderByDescending(x => x.Score)
            .Take(top)
            .Select(x => x.Chunk)
            .ToList();
    }

    private static float Cosine(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        float dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        return dot / (MathF.Sqrt(normA) * MathF.Sqrt(normB));
    }

    private static IEnumerable<string> Chunk(string text, int maxChars)
    {
        var current = new StringBuilder();
        foreach (var paragraph in text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            if (current.Length > 0 && current.Length + paragraph.Length > maxChars)
            {
                yield return current.ToString();
                current.Clear();
            }
            current.AppendLine(paragraph).AppendLine();
        }
        if (current.Length > 0) yield return current.ToString();
    }
}