using System.Text.Json;
using CareCompanion.Core;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;

namespace CareCompanion.cli.scenarios
{
    public static class DischargeRecordBuilder
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

        public static async Task RunAsync(FoundrySettings s)
        {
            Kernel kernel = KernelFactory.Create(s);
            var chat = kernel.GetRequiredService<IChatCompletionService>();
            var note = await File.ReadAllTextAsync(Path.Combine(s.DataPath, "discharge_note.md"));

            var history = new ChatHistory(
                "Extract the requested fields from the discharge note. Use only facts in the note. Dates as YYYY-MM-DD.");
            history.AddUserMessage(note);

            var settings = new AzureOpenAIPromptExecutionSettings { ResponseFormat = typeof(DischargeRecord) };
            var reply = await chat.GetChatMessageContentAsync(history, settings, kernel);

            var record = JsonSerializer.Deserialize<DischargeRecord>(reply.Content!, Json)!;
            var json = JsonSerializer.Serialize(record, Json);
            await File.WriteAllTextAsync(Path.Combine(s.DataPath, "discharge_record.json"), json);
            Console.WriteLine(json);
        }

    }
}
