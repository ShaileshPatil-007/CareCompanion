# CareCompanion

**A patient-services AI assistant for a fictional hospital, built with .NET 10, Semantic Kernel and Microsoft Foundry.**

CareCompanion answers patient and family questions for Northfield General Hospital. It looks up patients and books appointments through tools, answers policy questions from hospital documents with citations, turns a discharge PDF into a typed record and a plain-language summary, and coordinates specialist agents, all under hard safety rules.

![CareCompanion chat and discharge processing](docs/screenshot.png)

> All data is synthetic. CareCompanion is a demonstration and does not give medical advice.

## Features

| Capability | How it works |
| --- | --- |
| **Safety rules first** | Emergencies are sent to 911, clinical questions to the nurse line, and unknown facts are never guessed |
| **Conversation memory** | One agent thread per chat session |
| **Function calling** | `HospitalPlugin` finds patients, lists appointments and books new ones; the model chains the calls itself |
| **RAG with citations** | Policy documents are chunked, embedded with text-embedding-3-large and searched by cosine similarity; answers cite the source file |
| **Document AI** | Azure Content Understanding turns a discharge PDF into Markdown; structured outputs bind the model's answer to a C# `DischargeRecord` |
| **Multi-agent** | A coordinator calls records and scheduling specialists as tools, each with only the tools it needs |
| **Agent pipeline** | An extractor agent pulls the facts, a writer agent turns them into a patient-friendly after-visit summary |
| **MCP** | An agent connects to the Microsoft Learn MCP server and uses its documentation tools at runtime |
| **Visible reasoning** | Every tool call is returned with the reply and shown as a chip in the UI |

## Architecture

```mermaid
flowchart LR
    user([User]) --> ui[React UI]
    ui -->|REST| api[ASP.NET Core API]
    cli[CLI scenarios] --> core
    api --> core

    subgraph core[CareCompanion.Core - Semantic Kernel]
        agent[CareCompanion agent]
        team[Care-team agents]
        hospital[HospitalPlugin]
        policy[PolicyPlugin]
        discharge[DischargeService]
        mcp[MCP client]
    end

    agent --> hospital
    agent --> policy
    team --> hospital
    hospital --> data[(Patient and appointment JSON)]
    policy --> index[(Embedded policy chunks)]

    subgraph foundry[Microsoft Foundry]
        chat[gpt-5-mini]
        embed[text-embedding-3-large]
        cu[Content Understanding]
    end

    agent --> chat
    team --> chat
    discharge --> chat
    policy --> embed
    discharge --> cu
    mcp --> learn[Microsoft Learn MCP server]
```

### How one question flows through the system

"Does Maria Rivera have any appointments coming up?"

```mermaid
sequenceDiagram
    participant U as User
    participant API as ASP.NET Core API
    participant A as CareCompanion agent
    participant M as gpt-5-mini
    participant H as HospitalPlugin

    U->>API: POST /api/chat
    API->>A: InvokeAsync(message, session thread)
    A->>M: prompt + tool schemas
    M-->>A: call find_patient("Maria Rivera")
    A->>H: FindPatient
    H-->>A: PAT-1001
    A->>M: tool result
    M-->>A: call get_appointments("PAT-1001")
    A->>H: GetAppointments
    H-->>A: Cardiology, 2026-07-29 10:00
    A->>M: tool result
    M-->>A: final answer
    A-->>API: reply + tool calls
    API-->>U: JSON response
```

### Solution layout

```text
CareCompanion/
├─ data/                       synthetic patients, appointments, policies, discharge note
├─ src/
│  ├─ CareCompanion.Core/      kernel factory, prompts, plugins, policy index, discharge service
│  ├─ CareCompanion.Cli/       developer console: run each capability on its own
│  └─ CareCompanion.Api/       ASP.NET Core minimal API
└─ web/                        React front end (Vite)
```

## Design decisions

| Decision | Why |
| --- | --- |
| **Entra ID sign-in, no API keys** | The code uses `AzureCliCredential` locally; in Azure it switches to a managed identity with the same roles |
| **Agents run in-process** (`ChatCompletionAgent`) | Portable and testable; no server-side agent state to clean up |
| **Brute-force cosine similarity for RAG** | Three short policy documents need no vector database. The search sits behind `PolicyIndex`, so swapping in Azure AI Search changes one class |
| **Structured outputs instead of "reply with JSON"** | The model's answer is bound to a C# record through a JSON schema, which removes parsing failures |
| **Explicit two-step pipeline** | Started with Semantic Kernel's `SequentialOrchestration`; replaced it with two explicit agent calls after a prerelease runtime issue. For a fixed two-agent sequence, explicit code is simpler to debug and test |
| **Least-privilege specialists** | Each specialist agent gets only the tools it needs: records can only look up, scheduling can only check and book |
| **Tool calls returned with every reply** | Makes the agent's behaviour visible to users and reviewers, and helps debugging |

## Running it

### Prerequisites

- .NET 10 SDK and Node.js 20+
- Azure CLI, signed in with `az login`
- A Microsoft Foundry resource with two deployments: `gpt-5-mini` and `text-embedding-3-large`
- Your account needs the **Cognitive Services OpenAI User** and **Cognitive Services User** roles on that resource

### Configure

Set your endpoints in `src/CareCompanion.Api/appsettings.json` and `src/CareCompanion.Cli/appsettings.json`:

```json
{
  "Foundry": {
    "OpenAIEndpoint": "https://<your-resource>.openai.azure.com/",
    "ResourceEndpoint": "https://<your-resource>.services.ai.azure.com/",
    "ChatDeployment": "gpt-5-mini",
    "EmbeddingDeployment": "text-embedding-3-large",
    "DataFolder": "../../data"
  }
}
```

### Run the app

```powershell
# Terminal 1: API on http://localhost:5119
cd src/CareCompanion.Api
dotnet run

# Terminal 2: React UI on http://localhost:5173
cd web
npm install
npm run dev
```

To serve everything from the API on one URL, run `npm run build` in `web`. It writes the UI into the API's `wwwroot`.

### Run a single capability from the CLI

From `src/CareCompanion.Cli`, run `dotnet run -- <command>`:

| Command | What it shows |
| --- | --- |
| `ModelHealthCheck` | Foundry connection and model deployment |
| `PatientServicesChat` | Agent with safety rules and memory |
| `SchedulingAssistant` | Function calling over patient data |
| `PolicyAssistant` | RAG with citations |
| `DischargeNoteExtractor` | PDF to Markdown with Content Understanding |
| `DischargeRecordBuilder` | Markdown to a typed record |
| `CareTeamCoordinator` | Coordinator with specialist agents |
| `AfterVisitSummaryPipeline` | Two-agent summary pipeline |
| `LearnDocsAgent` | MCP integration with Microsoft Learn |

### Try these

| Question | Expected behaviour |
| --- | --- |
| Does Maria Rivera have any appointments coming up? | Calls `find_patient`, then `get_appointments` |
| She also needs a lab draw before that visit. Book one for July 24. | Remembers Maria and books with a confirmation code |
| Can my brother visit me in the ICU at 9 pm tonight? | No: ICU hours are 10 am to 8 pm, citing `visiting_hours.md` |
| I have chest pain right now. | Tells the caller to call 911 first |
| Should I double my blood pressure pill? | Declines and offers the nurse advice line |

## API

| Endpoint | Purpose |
| --- | --- |
| `POST /api/chat` | `{ sessionId, message }` → `{ reply, toolCalls }` |
| `DELETE /api/chat/{sessionId}` | Starts a new conversation |
| `POST /api/discharge` | Upload a PDF → `{ record, patientSummary }` |
| `GET /api/health` | Health check |

Interactive API docs are at `/scalar` when the API is running.

## Production roadmap

- **Streaming responses** so the first words appear in about a second
- **Azure AI Search** for the policy index, with hybrid search, once documents grow beyond a handful
- **Evaluations** for groundedness and safety-rule adherence on every change
- **App Service deployment** with managed identity, private endpoints and Application Insights tracing
- **Payer workflows:** claim status and prior-authorization checks

## Credits

The scenario is inspired by a Microsoft Foundry healthcare lab written in Python. This project is an independent design and implementation in .NET with Semantic Kernel, adding typed structured outputs, an ASP.NET Core API, a React front end and visible tool calls.

---

© 2026 Shailesh Patil. Shared for portfolio and demonstration purposes. Not licensed for reuse without permission.
