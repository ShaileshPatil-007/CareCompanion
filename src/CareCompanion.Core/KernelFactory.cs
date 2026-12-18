using Azure.Identity;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;

namespace CareCompanion.Core
{
    public static class KernelFactory
    {
        public static readonly AzureCliCredential Credential = new();

        public static Kernel Create(FoundrySettings s)
        {
            var builder = Kernel.CreateBuilder();
            builder.AddAzureOpenAIChatCompletion(s.ChatDeployment, s.OpenAIEndpoint, Credential);
            builder.AddAzureOpenAIEmbeddingGenerator(s.EmbeddingDeployment, s.OpenAIEndpoint, Credential);
            var kernel = builder.Build();
            kernel.AutoFunctionInvocationFilters.Add(new ToolLogFilter());
            return kernel;
        }

        // Lets the model call any plugin function on the kernel.
        public static KernelArguments AutoTools() =>
            new(new AzureOpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            });

    }

    public sealed class ToolLogFilter : IAutoFunctionInvocationFilter
    {
        public async Task OnAutoFunctionInvocationAsync(
            AutoFunctionInvocationContext context,
            Func<AutoFunctionInvocationContext, Task> next)
        {
            var args = string.Join(", ", context.Arguments?.Select(a => $"{a.Key}={a.Value}") ?? []);
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"  [tool] {context.Function.PluginName}.{context.Function.Name}({args})");
            ToolCallLog.Add($"{context.Function.PluginName}.{context.Function.Name}");
            try
            {
                await next(context);
                var result = context.Result?.ToString() ?? "(null)";
                Console.WriteLine($"  [result] {(result.Length > 200 ? result[..200] + "..." : result)}");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"  [error] {ex}");
                throw;
            }
            finally
            {
                Console.ResetColor();
            }
        }
    }

}
