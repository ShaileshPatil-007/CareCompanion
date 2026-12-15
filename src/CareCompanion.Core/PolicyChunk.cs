using Microsoft.Extensions.VectorData;

namespace CareCompanion.Core
{
    public sealed class PolicyChunk
    {
        [VectorStoreKey] public string Id { get; set; } = "";
        [VectorStoreData] public string Source { get; set; } = "";
        [VectorStoreData] public string Text { get; set; } = "";
        [VectorStoreVector(3072)] public ReadOnlyMemory<float> Embedding { get; set; }  // 3072 = text-embedding-3-large

    }
}
