using Azure;
using Azure.AI.ContentUnderstanding;
using CareCompanion.Core;

namespace CareCompanion.cli
{
    public static class DischargeNoteExtractor
    {
        public static async Task RunAsync(FoundrySettings s)
        {
            // Resource root endpoint, not the OpenAI endpoint
            var client = new ContentUnderstandingClient(new Uri(s.ResourceEndpoint), KernelFactory.Credential);
            var pdfPath = Path.Combine(s.DataPath, "discharge_note.pdf");

            Console.WriteLine("Analyzing discharge_note.pdf (10-30 seconds)...");
            var operation = await client.AnalyzeBinaryAsync(
                WaitUntil.Completed,
                "prebuilt-layout",
                BinaryData.FromBytes(await File.ReadAllBytesAsync(pdfPath)));

            var markdown = operation.Value.Contents[0].Markdown;   // one input -> one content item
            var outPath = Path.ChangeExtension(pdfPath, ".md");
            await File.WriteAllTextAsync(outPath, markdown);

            Console.WriteLine($"Saved {outPath}\n first lines...");
            Console.WriteLine(string.Join('\n', markdown.Split('\n').Take(12)));
        }

    }
}
