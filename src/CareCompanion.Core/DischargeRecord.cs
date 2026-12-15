using System;
using System.Collections.Generic;
using System.Text;

namespace CareCompanion.Core
{
    public sealed record Medication(string Name, string Dose, string Schedule);
    public sealed record FollowUp(string Department, string Timeframe);

    public sealed record DischargeRecord(
     string PatientName,
     string DischargeDate,          // YYYY-MM-DD
     string Diagnosis,
     List<Medication> Medications,
     FollowUp FollowUp,
     List<string> WarningSigns);

}
