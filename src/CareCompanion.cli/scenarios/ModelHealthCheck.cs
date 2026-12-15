using CareCompanion.Core;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace CareCompanion.cli.scenarios
{
    public static class ModelHealthCheck
    {
        public static async Task RunAsync(FoundrySettings s)
        {
            Kernel kernel = KernelFactory.Create(s);
            var chat = kernel.GetRequiredService<IChatCompletionService>();
            var reply = await chat.GetChatMessageContentAsync(
                "In two sentences, describe what a hospital care coordinator does.");
            Console.WriteLine(reply.Content);
        }

    }
}
