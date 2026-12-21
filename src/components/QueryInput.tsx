import type { FormEvent } from "react";
import { ArrowRight, CornerDownLeft, Square } from "lucide-react";

const examples = [
  "Choose a background job system",
  "Compare storage options for a growing app",
  "Plan a staged service rollout",
];

export default function QueryInput({ query, setQuery, busy, start, cancel }: {
  query: string;
  setQuery: (query: string) => void;
  busy: boolean;
  start: () => void;
  cancel: () => void;
}) {
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!busy && query.trim()) start();
  }

  return <section className="panel composer">
    <div className="panel-header">
      <span className="icon-tile"><CornerDownLeft size={19} aria-hidden="true" /></span>
      <div><h2>Decision brief</h2><p>Describe the choice, its context, and any constraints.</p></div>
    </div>
    <form onSubmit={submit}>
      <label htmlFor="decision-query">What are you deciding?</label>
      <textarea id="decision-query" rows={6} maxLength={4000} disabled={busy} value={query}
        placeholder="For example, what should we use to process background jobs for a small team?"
        onChange={event => setQuery(event.target.value)} />
      <div className="composer-footer">
        <span className="count">{query.length.toLocaleString()} / 4,000</span>
        {busy
          ? <button type="button" className="button secondary" onClick={cancel}><Square size={15} aria-hidden="true" /> Cancel run</button>
          : <button type="submit" className="button primary" disabled={!query.trim()}>Run analysis <ArrowRight size={17} aria-hidden="true" /></button>}
      </div>
    </form>
    <div className="examples">
      <span>Try an example</span>
      <div>{examples.map(example => <button type="button" key={example} disabled={busy} onClick={() => setQuery(example)}>{example}</button>)}</div>
    </div>
  </section>;
}
