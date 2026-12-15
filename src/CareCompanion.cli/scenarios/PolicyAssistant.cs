using System;
using System.Collections.Generic;
using System.Text;
using CareCompanion.Core;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;

namespace CareCompanion.cli.scenarios
{
    public static class PolicyAssistant
    {
        public static async Task RunAsync(FoundrySettings s)
        {
            Kernel kernel = KernelFactory.Create(s);
            var embedder = kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();

            var index = new PolicyIndex(embedder);
            await index.BuildAsync(Path.Combine(s.DataPath, "policies"));
            kernel.Plugins.AddFromObject(new PolicyPlugin(index), "Policies");

            ChatCompletionAgent agent = new()
            {
                Name = "CareCompanion",
                Instructions = Prompts.CareCompanionWithPolicies,
                Kernel = kernel,
                Arguments = KernelFactory.AutoTools()
            };
            await ConsoleChat.RunAsync(agent);
        }

    }
}
