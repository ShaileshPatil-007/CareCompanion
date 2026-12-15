using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;

namespace CareCompanion.Core
{
    public static class ConsoleChat
    {
        public static async Task RunAsync(Agent agent)
        {
            AgentThread? thread = null;
            Console.WriteLine($"{agent.Name} ready. Type 'quit' to exit.");
            while (true)
            {
                Console.Write("\nYou: ");
                var input = Console.ReadLine()?.Trim();
                if (string.IsNullOrEmpty(input)) continue;
                if (input is "quit" or "exit") break;

                await foreach (AgentResponseItem<ChatMessageContent> item in agent.InvokeAsync(input, thread))
                {
                    Console.WriteLine($"\n{agent.Name}: {item.Message.Content}");
                    thread = item.Thread;   // keep the same thread = memory
                }
            }
        }

    }
}
