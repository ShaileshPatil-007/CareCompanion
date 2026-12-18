import { useEffect, useRef, useState } from "react";
import { resetChat, sendChat } from "../api";

const SAMPLES = [
  "Does Maria Rivera have any appointments coming up?",
  "She also needs a lab draw before that visit. Book one for July 24.",
  "Can my brother visit me in the ICU at 9 pm tonight?",
  "Can I get an itemized bill?",
  "I have chest pain right now."
];

const WELCOME = {
  role: "assistant",
  text: "Hi, I'm CareCompanion. I can help with appointments, visiting hours, billing and discharge questions.",
  toolCalls: []
};

export default function ChatPanel() {
  const [sessionId, setSessionId] = useState(() => crypto.randomUUID());
  const [messages, setMessages] = useState([WELCOME]);
  const [input, setInput] = useState("");
  const [busy, setBusy] = useState(false);
  const listRef = useRef(null);

  // Keep the newest message in view
  useEffect(() => {
    listRef.current?.scrollTo({ top: listRef.current.scrollHeight, behavior: "smooth" });
  }, [messages, busy]);

  async function send(text) {
    const message = text.trim();
    if (!message || busy) return;

    setMessages(m => [...m, { role: "user", text: message }]);
    setInput("");
    setBusy(true);
    try {
      const res = await sendChat(sessionId, message);
      setMessages(m => [...m, { role: "assistant", text: res.reply, toolCalls: res.toolCalls }]);
    } catch (err) {
      setMessages(m => [...m, { role: "error", text: `Something went wrong: ${err.message}` }]);
    } finally {
      setBusy(false);
    }
  }

  async function newConversation() {
    try {
      await resetChat(sessionId);
    } catch {
      // The new session id starts clean anyway
    }
    setSessionId(crypto.randomUUID());
    setMessages([{ role: "assistant", text: "New conversation started. How can I help?", toolCalls: [] }]);
  }

  function onSubmit(e) {
    e.preventDefault();
    send(input);
  }

  return (
    <section className="panel chat">
      <div className="panel-head">
        <h2>Chat</h2>
        <button type="button" onClick={newConversation} disabled={busy}>New conversation</button>
      </div>

      <div className="messages" ref={listRef}>
        {messages.map((m, i) => (
          <div key={i} className={`msg ${m.role}`}>
            {m.text}
            {m.toolCalls?.length > 0 && (
              <div className="tools">
                {m.toolCalls.map((call, j) => <span key={j} className="tool">{call}</span>)}
              </div>
            )}
          </div>
        ))}
        {busy && <div className="msg assistant typing">CareCompanion is thinking…</div>}
      </div>

      <div className="samples">
        {SAMPLES.map(s => (
          <button key={s} type="button" onClick={() => send(s)} disabled={busy}>{s}</button>
        ))}
      </div>

      <form className="composer" onSubmit={onSubmit}>
        <input
          value={input}
          onChange={e => setInput(e.target.value)}
          placeholder="Ask about appointments, visiting hours, billing..."
          autoComplete="off"
        />
        <button className="primary" type="submit" disabled={busy || !input.trim()}>Send</button>
      </form>
    </section>
  );
}
