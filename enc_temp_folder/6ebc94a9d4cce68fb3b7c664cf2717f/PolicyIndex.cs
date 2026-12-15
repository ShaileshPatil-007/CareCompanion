using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using Microsoft.SemanticKernel.Connectors.InMemory;

namespace CareCompanion.Core
{
    public sealed class PolicyIndex(IEmbeddingGenerator<string, Embedding<float>> embedder)
    {
        private readonly VectorStoreCollection<string, PolicyChunk> _collection =
        new InMemoryVectorStore().GetCollection<string, PolicyChunk>("policies");

        public async Task BuildAsync(string policyFolder)
        {
            await _collection.EnsureCollectionExistsAsync();
            foreach (var file in Directory.EnumerateFiles(policyFolder))
            {
                var text = (await File.ReadAllTextAsync(file)).Replace("\r\n", "\n");
                var i = 0;
                foreach (var chunk in Chunk(text, maxChars: 1200))
                {
                    await _collection.UpsertAsync(new PolicyChunk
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

        public async Task<List<PolicyChunk>> SearchAsync(string query, int top = 3)
        {
            var vector = await embedder.GenerateVectorAsync(query);
            var hits = new List<PolicyChunk>();
            await foreach (var result in _collection.SearchAsync(vector, top))
                hits.Add(result.Record);
            return hits;
        }

        // Groups paragraphs into chunks of up to maxChars so each chunk keeps whole rules together.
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
}
