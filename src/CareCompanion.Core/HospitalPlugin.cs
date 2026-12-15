using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace CareCompanion.Core
{
    public sealed record BookingConfirmation(
    string Status, string ConfirmationCode, string PatientId,
    string Department, string Date, string Instructions);

    public sealed class HospitalPlugin(HospitalData data)
    {
        [KernelFunction("find_patient")]
        [Description("Look up patient records by name in the hospital registry.")]
        public IEnumerable<Patient> FindPatient(
        [Description("Full or partial patient name, e.g. 'Rivera'")] string name) =>
        data.Patients.Where(p => p.Name.Contains(name, StringComparison.OrdinalIgnoreCase));

        [KernelFunction("get_appointments")]
        [Description("Return all upcoming appointments for a patient ID.")]
        public IEnumerable<Appointment> GetAppointments(
        [Description("Patient identifier, e.g. 'PAT-1001'")] string patientId) =>
        data.Appointments.Where(a => a.PatientId == patientId).OrderBy(a => a.Datetime);

        [KernelFunction("book_appointment")]
        [Description("Book a new appointment and return the confirmation details.")]
        public BookingConfirmation BookAppointment(
        [Description("Patient identifier, e.g. 'PAT-1001'")] string patientId,
        [Description("Department, e.g. 'Cardiology'")] string department,
        [Description("Preferred date, format YYYY-MM-DD")] string preferredDay)
        {
            if (data.Patients.All(p => p.Id != patientId))
                throw new ArgumentException($"Unknown patient ID {patientId}.");

            // Kept in memory only, like the Python mock: restart the app to reset the data.
            data.Appointments.Add(new Appointment(
                $"APT-{3001 + data.Appointments.Count}", patientId, department,
                "To be assigned", $"{preferredDay}T09:00", "To be confirmed", "confirmed"));

            return new BookingConfirmation(
                "confirmed",
                $"NGH-{patientId[^4..]}-{preferredDay.Replace("-", "")}",
                patientId, department, preferredDay,
                "Arrive 15 minutes early with photo ID and insurance card.");
        }

    }
}
