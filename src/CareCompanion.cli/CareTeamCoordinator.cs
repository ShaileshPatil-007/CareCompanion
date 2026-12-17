using CareCompanion.Core;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;

namespace CareCompanion.cli
{
    public static class CareTeamCoordinator
    {
        public static async Task RunAsync(FoundrySettings s)
        {
            var hospital = KernelPluginFactory.CreateFromObject(
            new HospitalPlugin(new HospitalData(s.DataPath)), "Hospital");

            Kernel recordsKernel = KernelFactory.Create(s);
            recordsKernel.Plugins.AddFromFunctions("Records", [hospital["find_patient"]]);

            ChatCompletionAgent records = new()
            {
                Name = "RecordsSpecialist",
                Description = "Looks up patient records by name in the registry.",
                Instructions = "You look up Northfield General patient records with your tool " +
                           "and report exactly what you find. Never invent data.",
                Kernel = recordsKernel,
                Arguments = KernelFactory.AutoTools()
            };

            Kernel schedulingKernel = KernelFactory.Create(s);

            schedulingKernel.Plugins.AddFromFunctions("Scheduling",
            [hospital["get_appointments"], hospital["book_appointment"]]);


            ChatCompletionAgent scheduler = new()
            {
                Name = "SchedulingSpecialist",
                Description = "Checks and books appointments for a known patient ID.",
                Instructions = "You handle appointment lookups and bookings for Northfield " +
                           "General using your tools. Require a patient ID; never invent appointments.",
                Kernel = schedulingKernel,
                Arguments = KernelFactory.AutoTools()
            };

            // Same tool names and descriptions as records.as_tool(...) / scheduler.as_tool(...) in Python

            Kernel coordinatorKernel = KernelFactory.Create(s);

            coordinatorKernel.Plugins.AddFromFunctions("CareTeam",
        [
            AgentKernelFunctionFactory.CreateFromAgent(records,
                "records_specialist", "Look up a patient's record by name."),
            AgentKernelFunctionFactory.CreateFromAgent(scheduler,
                "scheduling_specialist", "Check or book appointments for a patient ID.")
        ]);


            ChatCompletionAgent coordinator = new()
            {
                Name = "CareCoordinator",
                Instructions = "You are Northfield General's care coordinator. Break each request into steps, " +
                           "use the records specialist to identify patients and the scheduling specialist " +
                           "for appointments, then give the caller one clear, complete answer. " +
                           "Never give medical advice.",
                Kernel = coordinatorKernel,
                Arguments = KernelFactory.AutoTools()
            };

            // Verbatim task from lab06_care_team.py
            const string task =
                "Maria Rivera was discharged on July 15 after a cardiac procedure. Check whether she already " +
                "has a cardiology follow-up on the books; her discharge papers say she needs one within two " +
                "weeks. If she doesn't, book cardiology for 2026-07-28.";

            await foreach (var item in coordinator.InvokeAsync(task))
                Console.WriteLine($"{coordinator.Name}: {item.Message.Content}");
        }


    }
}
