using System.Text.Json;

namespace CareCompanion.Core
{

    // Shapes match data/patients.json and data/appointments.json (FHIR-style mock records).
    // JSON keys map by name, case-insensitive: "id" -> Id, "birthDate" -> BirthDate, "datetime" -> Datetime.

    public sealed record Patient(
    string Id, string Name, string BirthDate, string Phone,
    string PrimaryCareProvider, string Notes);

    public sealed record Appointment(
        string AppointmentId, string PatientId, string Department, string Provider,
        string Datetime, string Location, string Status);

    public sealed class HospitalData
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public List<Patient> Patients { get; }
        public List<Appointment> Appointments { get; }

        public HospitalData(string dataPath)
        {
            Patients = Load<Patient>(Path.Combine(dataPath, "patients.json"));
            Appointments = Load<Appointment>(Path.Combine(dataPath, "appointments.json"));
        }

        private static List<T> Load<T>(string path) =>
            JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), Json) ?? [];

    }
}
