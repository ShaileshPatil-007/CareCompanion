using System.Collections.Concurrent;
using CareCompanion.Core;
using Microsoft.SemanticKernel.Agents;
using Scalar.AspNetCore;
using Microsoft.AspNetCore.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var settings = builder.Configuration.GetSection("Foundry").Get<FoundrySettings>()!;
builder.Services.AddSingleton(settings);
builder.Services.AddSingleton(await CareCompanionFactory.CreateAssistantAsync(settings)); // indexes policies once at startup
builder.Services.AddSingleton<DischargeService>();
builder.Services.AddSingleton<ConcurrentDictionary<string, AgentThread>>();  // one memory thread per chat session
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();   // interactive docs at /scalar
app.UseDefaultFiles();
app.UseStaticFiles();          // wwwroot/index.html: the chat page, next phase

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/chat", async (ChatRequest req, ChatCompletionAgent agent,
                                ConcurrentDictionary<string, AgentThread> threads, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Message))
        return Results.BadRequest("Message is required.");

    var toolCalls = ToolCallLog.Begin();
    threads.TryGetValue(req.SessionId, out var thread);

    var reply = new System.Text.StringBuilder();
    await foreach (var item in agent.InvokeAsync(req.Message, thread, cancellationToken: ct))
    {
        reply.Append(item.Message.Content);
        threads[req.SessionId] = item.Thread;
    }
    return Results.Ok(new ChatResponse(reply.ToString(), toolCalls));
});

app.MapDelete("/api/chat/{sessionId}", (string sessionId, ConcurrentDictionary<string, AgentThread> threads) =>
{
    threads.TryRemove(sessionId, out _);
    return Results.NoContent();
});

app.MapPost("/api/discharge", async (IFormFile file, DischargeService discharge, CancellationToken ct) =>
{
    if (file.Length == 0 || !file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        return Results.BadRequest("Upload a PDF file.");

    await using var stream = file.OpenReadStream();
    return Results.Ok(await discharge.ProcessAsync(stream, ct));
})
.DisableAntiforgery();   // required for file uploads in minimal APIs

app.Run();

public record ChatRequest(string SessionId, string Message);
public record ChatResponse(string Reply, IReadOnlyList<string> ToolCalls);