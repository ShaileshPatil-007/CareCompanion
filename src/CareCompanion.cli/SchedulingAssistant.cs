using CareCompanion.Core;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;

namespace CareCompanion.cli
{
    public static class SchedulingAssistant
    {
        public static async Task RunAsync(FoundrySettings s)
        {
            Kernel kernel = KernelFactory.Create(s);
            kernel.Plugins.AddFromObject(new HospitalPlugin(new HospitalData(s.DataPath)), "Hospital");

            ChatCompletionAgent agent = new()
            {
                Name = "SchedulingAssistant",
                Instructions = Prompts.Scheduler,
                Kernel = kernel,
                Arguments = KernelFactory.AutoTools()   // without this the model never calls tools
            };
            await ConsoleChat.RunAsync(agent);
        }

    }
}
