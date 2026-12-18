import { useState } from "react";
import { processDischarge } from "../api";

function Card({ title, children }) {
  return (
    <div className="card">
      <h3>{title}</h3>
      {children}
    </div>
  );
}

export default function DischargePanel() {
  const [file, setFile] = useState(null);
  const [busy, setBusy] = useState(false);
  const [status, setStatus] = useState("");
  const [result, setResult] = useState(null);

  async function process() {
    if (!file) {
      setStatus("Choose a PDF first.");
      return;
    }
    setBusy(true);
    setResult(null);
    setStatus("Reading the PDF, building the record and writing the summary… (about a minute)");
    try {
      setResult(await processDischarge(file));
      setStatus("Done.");
    } catch (err) {
      setStatus(`Something went wrong: ${err.message}`);
    } finally {
      setBusy(false);
    }
  }

  const r = result?.record;

  return (
    <section className="panel">
      <div className="panel-head">
        <h2>Discharge documents</h2>
        <span>PDF → record → patient summary</span>
      </div>

      <div className="discharge-body">
        <div className="upload">
          Upload a discharge note (PDF)
          <input type="file" accept="application/pdf" onChange={e => setFile(e.target.files?.[0] ?? null)} />
          <button className="primary" type="button" onClick={process} disabled={busy}>
            {busy ? "Processing…" : "Process document"}
          </button>
        </div>

        {status && <div className="status">{status}</div>}

        {r && (
          <>
            <Card title="Discharge record">
              <dl>
                <dt>Patient</dt><dd>{r.patientName}</dd>
                <dt>Discharged</dt><dd>{r.dischargeDate}</dd>
                <dt>Diagnosis</dt><dd>{r.diagnosis}</dd>
                <dt>Follow-up</dt>
                <dd>{r.followUp ? `${r.followUp.department}, ${r.followUp.timeframe}` : "—"}</dd>
              </dl>
            </Card>

            <Card title="Medications">
              <ul>
                {r.medications?.map((m, i) => <li key={i}>{m.name} {m.dose}, {m.schedule}</li>)}
              </ul>
            </Card>

            <Card title="Warning signs">
              <ul>
                {r.warningSigns?.map((s, i) => <li key={i}>{s}</li>)}
              </ul>
            </Card>

            <Card title="After-visit summary for the patient">
              <div className="summary">{result.patientSummary}</div>
            </Card>
          </>
        )}
      </div>
    </section>
  );
}
