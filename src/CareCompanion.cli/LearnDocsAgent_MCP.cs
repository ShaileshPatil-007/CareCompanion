using CareCompanion.Core;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using ModelContextProtocol.Client;

namespace CareCompanion.cli
{
    public static class LearnDocsAgent_MCP
    {
        public static async Task RunAsync(FoundrySettings s)
        {
            await using var mcp = await McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions
            {
                Name = "microsoft-learn",
                Endpoint = new Uri("https://learn.microsoft.com/api/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp
            }));

            var tools = await mcp.ListToolsAsync();
            Console.WriteLine($"Discovered: {string.Join(", ", tools.Select(t => t.Name))}");

            Kernel kernel = KernelFactory.Create(s);

            kernel.Plugins.AddFromFunctions("MicrosoftLearn", tools.Select(t => t.AsKernelFunction()));

            ChatCompletionAgent agent = new()
            {
                Name = "ITHelpdeskAgent",
                Instructions = "You help Northfield General's IT team with Azure and Microsoft Foundry questions. " +
                           "Always search the Microsoft Learn documentation with your tools before answering, " +
                           "and name the page your answer came from.",
                Kernel = kernel,
                Arguments = KernelFactory.AutoTools()
            };

            await foreach (var item in agent.InvokeAsync(
            "What is a Foundry project endpoint, and where do I find it in the portal?"))
                Console.WriteLine(item.Message.Content);


        }
    }
}