using CareCompanion.cli;
using CareCompanion.cli.scenarios;
using CareCompanion.Core;
using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .Build();
var s = config.GetSection("Foundry").Get<FoundrySettings>()!;

await (args.FirstOrDefault() switch
{
    //"ModelHealthCheck" => ModelHealthCheck.RunAsync(s),
    // "PatientServicesChat" => PatientServicesChat.RunAsync(s), 
    "SchedulingAssistant" => SchedulingAssistant.RunAsync(s),
    "PolicyAssistant" => PolicyAssistant.RunAsync(s),
    "DischargeNoteExtractor" => DischargeNoteExtractor.RunAsync(s),
    "DischargeRecordBuilder" => DischargeRecordBuilder.RunAsync(s),
    "CareTeamCoordinator" => CareTeamCoordinator.RunAsync(s),
    "AfterVisitSummaryPipeline" => AfterVisitSummaryPipeline.RunAsync(s),
    "LearnDocsAgent_MCP" => LearnDocsAgent_MCP.RunAsync(s),
    var other => throw new ArgumentException($"Unknown lab '{other}'. Try: dotnet run -- ModelHealthCheck")
});
