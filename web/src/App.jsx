import ChatPanel from "./components/ChatPanel";
import DischargePanel from "./components/DischargePanel";

export default function App() {
  return (
    <>
      <header className="app-header">
        <div className="brand">
          <div className="logo">C</div>
          <div>
            <h1>CareCompanion</h1>
            <p>Patient-services assistant · Northfield General Hospital</p>
          </div>
        </div>
        <div className="stack">.NET · Semantic Kernel · Microsoft Foundry · React</div>
      </header>

      <div className="notice">
        Demo with synthetic data only. CareCompanion does not give medical advice. In an emergency, call 911.
      </div>

      <main className="layout">
        <ChatPanel />
        <DischargePanel />
      </main>
    </>
  );
}
