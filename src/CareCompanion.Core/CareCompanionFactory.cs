using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;

namespace CareCompanion.Core
{
    public static class CareCompanionFactory
    {
        public static async Task<ChatCompletionAgent> CreateAssistantAsync(FoundrySettings s)
        {
            Kernel kernel = KernelFactory.Create(s);
            kernel.Plugins.AddFromObject(new HospitalPlugin(new HospitalData(s.DataPath)), "Hospital");

            var index = new PolicyIndex(kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>());
            await index.BuildAsync(Path.Combine(s.DataPath, "policies"));
            kernel.Plugins.AddFromObject(new PolicyPlugin(index), "Policies");

            return new ChatCompletionAgent
            {
                Name = "CareCompanion",
                Instructions = Prompts.CareCompanionWithPolicies + "\n\n" + Prompts.Scheduler,
                Kernel = kernel,
                Arguments = KernelFactory.AutoTools()
            };
        }
    }
}
