import { useEffect, useRef, useState } from "react";
import { ArrowRight, CircleAlert, GitFork, History, LayoutGrid } from "lucide-react";
import AgentProgress from "./components/AgentProgress";
import FinalReport from "./components/FinalReport";
import QueryInput from "./components/QueryInput";
import { getMode, getRuns, openRun, runDecision, type Mode, type RunSummary, type SavedRun, type Stage } from "./decision-api";

export default function App() {
  const [page, setPage] = useState<"workspace" | "history">("workspace");
  const [query, setQuery] = useState("");
  const [stage, setStage] = useState<Stage | null>(null);
  const [mode, setMode] = useState<Mode>();
  const [busy, setBusy] = useState(false);
  const [opening, setOpening] = useState<string>();
  const [report, setReport] = useState<SavedRun>();
  const [runs, setRuns] = useState<RunSummary[]>();
  const [error, setError] = useState("");
  const [historyError, setHistoryError] = useState("");
  const currentRequest = useRef<AbortController | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    getMode(controller.signal).then(data => setMode(data.mode)).catch(() => {});
    return () => {
      controller.abort();
      currentRequest.current?.abort();
    };
  }, []);

  useEffect(() => {
    if (page !== "history") return;
    const controller = new AbortController();
    getRuns(controller.signal).then(data => {
      setRuns(data);
      setHistoryError("");
    }).catch(error => {
      if (!controller.signal.aborted) setHistoryError(error instanceof Error ? error.message : "Could not load history.");
    });
    return () => controller.abort();
  }, [page, report]);

  async function start() {
    if (currentRequest.current || !query.trim()) return;
    const controller = new AbortController();
    currentRequest.current = controller;
    setBusy(true);
    setError("");
    setStage(null);
    setReport(undefined);
    try {
      setReport(await runDecision(query, setStage, controller.signal));
    } catch (error) {
      setError(controller.signal.aborted ? "Run cancelled." :
        error instanceof Error ? error.message : "Could not complete the decision run.");
    } finally {
      currentRequest.current = null;
      setBusy(false);
    }
  }

  async function selectRun(id: string) {
    if (opening || busy) return;
    setOpening(id);
    setHistoryError("");
    try {
      const saved = await openRun(id);
      setReport(saved);
      setQuery(saved.query);
      setError("");
      setStage(null);
      setPage("workspace");
    } catch (error) {
      setHistoryError(error instanceof Error ? error.message : "Could not open that report.");
    } finally {
      setOpening(undefined);
    }
  }

  return <>
    <header className="topbar">
      <div className="shell nav-row">
        <button className="brand" onClick={() => setPage("workspace")} aria-label="Decision Desk home">
          <span className="brand-mark"><GitFork size={21} aria-hidden="true" /></span>
          <span>Decision Desk</span>
        </button>
        <nav aria-label="Main navigation">
          <button aria-current={page === "workspace" ? "page" : undefined} onClick={() => setPage("workspace")}><LayoutGrid size={16} aria-hidden="true" /> Workspace</button>
          <button aria-current={page === "history" ? "page" : undefined} onClick={() => setPage("history")}><History size={16} aria-hidden="true" /> History</button>
        </nav>
        {mode && <span className="status-pill"><i />{mode === "Demo" ? "Demo mode" : "Gemini mode"}</span>}
      </div>
    </header>
    <main className="shell">
      {page === "workspace" ? <>
        <header className="intro">
          <p className="eyebrow">AI Decision Orchestrator</p>
          <h1>Make the next<br />decision <em>clearer.</em></h1>
          <p className="subtitle">Compare approaches, understand the trade-offs, and save a recommendation your team can review.</p>
          {mode === "Demo" && <p className="mode-help">Demo mode saves an illustrative report without sending your brief to Gemini.</p>}
        </header>
        <div className="workspace">
          <QueryInput query={query} setQuery={setQuery} busy={busy} start={start} cancel={() => currentRequest.current?.abort()} />
          <AgentProgress stage={stage} running={busy} done={Boolean(report)} />
        </div>
        {error && <p className="alert" role="alert"><CircleAlert size={18} aria-hidden="true" />{error}</p>}
        {report && <FinalReport run={report} />}
      </> : <>
        <header className="intro history-intro">
          <p className="eyebrow">Decision Desk</p><h1>Run history</h1>
          <p className="subtitle">Review the 25 most recent decisions saved to SQL Server.</p>
        </header>
        {historyError && <p className="alert" role="alert"><CircleAlert size={18} aria-hidden="true" />{historyError}</p>}
        <section className="panel history" aria-label="Saved decisions">
          {!historyError && !runs && <p className="notice" role="status">Loading saved decisions…</p>}
          {runs?.length === 0 && <p className="notice">Completed decisions will appear here.</p>}
          {runs?.map(run => <button className="history-row" key={run.id} disabled={busy || Boolean(opening)} onClick={() => selectRun(run.id)}>
            <span className="history-query">{run.query}</span>
            <span className="history-meta">{run.mode} · {new Date(run.createdAt).toLocaleString()} {opening === run.id ? "Opening…" : <ArrowRight size={16} aria-hidden="true" />}</span>
          </button>)}
        </section>
      </>}
    </main>
    <footer className="shell footer">Decision Desk <span>AI Decision Orchestrator</span></footer>
  </>;
}
