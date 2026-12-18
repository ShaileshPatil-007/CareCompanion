// Calls to the CareCompanion ASP.NET Core API

async function ensureOk(res) {
  if (!res.ok) {
    const detail = await res.text();
    throw new Error(detail || `${res.status} ${res.statusText}`);
  }
  return res;
}

// Returns { reply, toolCalls }
export async function sendChat(sessionId, message) {
  const res = await fetch("/api/chat", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ sessionId, message })
  });
  return (await ensureOk(res)).json();
}

export async function resetChat(sessionId) {
  await ensureOk(await fetch(`/api/chat/${encodeURIComponent(sessionId)}`, { method: "DELETE" }));
}

// Returns { record, patientSummary }
export async function processDischarge(file) {
  const form = new FormData();
  form.append("file", file);
  const res = await fetch("/api/discharge", { method: "POST", body: form });
  return (await ensureOk(res)).json();
}
