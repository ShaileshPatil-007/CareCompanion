using System.Text;
using System.Text.Json;
using Azure;
using Azure.AI.ContentUnderstanding;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;

namespace CareCompanion.Core
{
    public sealed record DischargeResult(DischargeRecord Record, string PatientSummary);

    public sealed class DischargeService(FoundrySettings s)
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public async Task<DischargeResult> ProcessAsync(Stream pdf, CancellationToken ct = default)
        {
            var markdown = await ExtractMarkdownAsync(pdf, ct);
            var record = await BuildRecordAsync(markdown, ct);
            var summary = await WriteSummaryAsync(markdown, ct);
            return new DischargeResult(record, summary);
        }

        // Same call as DischargeNoteExtractor: use the exact version that worked for you
        private async Task<string> ExtractMarkdownAsync(Stream pdf, CancellationToken ct)
        {
            var client = new ContentUnderstandingClient(new Uri(s.ResourceEndpoint), KernelFactory.Credential);
            var operation = await client.AnalyzeBinaryAsync(
                WaitUntil.Completed, "prebuilt-layout", await BinaryData.FromStreamAsync(pdf, ct));
            return operation.Value.Contents[0].Markdown;
        }

        // Same logic as DischargeRecordBuilder
        private async Task<DischargeRecord> BuildRecordAsync(string markdown, CancellationToken ct)
        {
            Kernel kernel = KernelFactory.Create(s);
            var chat = kernel.GetRequiredService<IChatCompletionService>();
            var history = new ChatHistory(
                "Extract the requested fields from the discharge note. Use only facts in the note. Dates as YYYY-MM-DD.");
            history.AddUserMessage(markdown);
            var settings = new AzureOpenAIPromptExecutionSettings { ResponseFormat = typeof(DischargeRecord) };
            var reply = await chat.GetChatMessageContentAsync(history, settings, kernel, ct);
            return JsonSerializer.Deserialize<DischargeRecord>(reply.Content!, Json)!;
        }

        // Same two-step pipeline as AfterVisitSummaryPipeline
        private async Task<string> WriteSummaryAsync(string markdown, CancellationToken ct)
        {
            Kernel kernel = KernelFactory.Create(s);
            ChatCompletionAgent extractor = new()
            {
                Name = "NoteExtractor",
                Instructions = "From the discharge note you are given, produce a terse bullet list of: diagnosis, " +
                               "each medication with dose and schedule, follow-up appointments, activity limits, " +
                               "and warning signs. Facts only - no interpretation, no advice.",
                Kernel = kernel
            };
            ChatCompletionAgent writer = new()
            {
                Name = "PatientWriter",
                Instructions = "Rewrite the extracted facts as a warm after-visit summary a patient can read at " +
                               "a sixth-grade level. Keep every fact, change none, add no medical advice. " +
                               "End with: 'Questions? Call your care team at 555-0100.'",
                Kernel = kernel
            };
            var facts = await RunAgentAsync(extractor, "Create the after-visit summary for this note:\n\n" + markdown, ct);
            return await RunAgentAsync(writer, facts, ct);
        }

        private static async Task<string> RunAgentAsync(ChatCompletionAgent agent, string input, CancellationToken ct)
        {
            var text = new StringBuilder();
            await foreach (var item in agent.InvokeAsync(input, cancellationToken: ct))
                text.Append(item.Message.Content);
            return text.ToString();
        }
    }
}
