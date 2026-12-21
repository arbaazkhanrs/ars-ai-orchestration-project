import { ClipboardList, Target } from "lucide-react";
import type { SavedRun } from "../decision-api";

export default function FinalReport({ run }: { run: SavedRun }) {
  const { analysis, planning, evaluation, recommendation } = run.report;
  const confidence = Math.max(0, Math.min(100, Number(recommendation.confidence) || 0));
  return <section className="report" aria-labelledby="report-title">
    <div className="section-heading"><h2 id="report-title">Decision report</h2><span className="status-pill">{run.mode === "Demo" ? "Demo example" : "Gemini"}</span></div>
    <article className="panel recommendation">
      <div>
        <div className="recommend-label"><Target size={17} aria-hidden="true" /> Recommendation</div>
        <h3>{recommendation.recommendedOption}</h3>
        <p>{recommendation.executiveSummary}</p>
      </div>
      <div className="confidence"><strong>{confidence}%</strong><span>{run.mode === "Demo" ? "Example confidence" : "Model confidence"}</span>
        <progress aria-label="Confidence score" max={100} value={confidence} /></div>
    </article>
    <div className="report-grid">
      <article className="panel detail">
        <h3><ClipboardList size={18} aria-hidden="true" /> Decision context</h3>
        <p className="strong">{analysis.goal}</p><p>{analysis.context}</p>
        {(analysis.constraints ?? []).length > 0 && <ul className="constraints">{(analysis.constraints ?? []).map((value, index) => <li key={index}>{value}</li>)}</ul>}
      </article>
      <article className="panel detail"><h3>Rationale</h3><p>{recommendation.reasoning}</p></article>
    </div>
    <h3 className="comparison-title">Compare approaches</h3>
    <div className="options">
      {(evaluation.evaluations ?? []).map((item, index) => {
        const plan = (planning.approaches ?? []).find(approach => approach?.title === item?.option);
        if (!item) return null;
        return <article className="panel detail option" key={index}>
          <h4>{item.option}</h4>
          {plan?.description && <p>{plan.description}</p>}
          <h5>Advantages</h5>
          <ul>{(item.pros ?? []).map((value, i) => <li key={i}>{value}</li>)}</ul>
          <h5>Trade-offs</h5>
          <ul>{(item.cons ?? []).map((value, i) => <li key={i}>{value}</li>)}</ul>
          <dl>
            <dt>Complexity</dt><dd>{item.complexity}</dd>
            <dt>Cost</dt><dd>{item.costEstimation}</dd>
            <dt>Maintenance</dt><dd>{item.maintainability}</dd>
          </dl>
        </article>;
      })}
    </div>
  </section>;
}
