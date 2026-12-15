using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace CareCompanion.Core
{
    public sealed class PolicyPlugin(PolicyIndex index)
    {
        [KernelFunction("search_policies")]
        [Description("Searches Northfield General's official policy documents (visiting hours, billing, " +
                 "parking, discharge). Returns excerpts, each with its source file for citation.")]
        public async Task<string> SearchPoliciesAsync([Description("What to look up")] string query)
        {
            var hits = await index.SearchAsync(query);
            return hits.Count == 0
                ? "No matching policy found."
                : string.Join("\n---\n", hits.Select(h => $"[source: {h.Source}]\n{h.Text}"));
        }

    }
}
