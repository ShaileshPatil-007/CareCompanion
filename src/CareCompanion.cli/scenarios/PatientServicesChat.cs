using CareCompanion.Core;
using Microsoft.SemanticKernel.Agents;

namespace CareCompanion.cli.scenarios
{
    public static class PatientServicesChat
    {
        public static async Task RunAsync(FoundrySettings s)
        {
            ChatCompletionAgent agent = new()
            {
                Name = "CareCompanion",
                Instructions = Prompts.CareCompanion,
                Kernel = KernelFactory.Create(s)
            };
            await ConsoleChat.RunAsync(agent);
        }

    }
}
