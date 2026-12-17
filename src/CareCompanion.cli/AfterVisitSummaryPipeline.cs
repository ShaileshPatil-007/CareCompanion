using CareCompanion.Core;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;

namespace CareCompanion.cli
{
    public static class AfterVisitSummaryPipeline
    {
        public static async Task RunAsync(FoundrySettings s)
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

            var note = await File.ReadAllTextAsync(Path.Combine(s.DataPath, "discharge_note.md"));

            // Step 1: extract the facts
            var facts = await RunAgentAsync(extractor, "Create the after-visit summary for this note:\n\n" + note);
            Console.WriteLine($"\n# {extractor.Name}\n{facts}");

            // Step 2: rewrite them for the patient
            var summary = await RunAgentAsync(writer, facts);
            Console.WriteLine($"\n# {writer.Name}\n{summary}");

            await File.WriteAllTextAsync(Path.Combine(s.DataPath, "after_visit_summary.md"), summary);
        }

        private static async Task<string> RunAgentAsync(ChatCompletionAgent agent, string input)
        {
            var text = new System.Text.StringBuilder();
            await foreach (var item in agent.InvokeAsync(input))
                text.Append(item.Message.Content);
            return text.ToString();
        }
    }
}