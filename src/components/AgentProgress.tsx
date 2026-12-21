import { ArrowLeftRight, Check, FileText, GitBranch, LoaderCircle, ScanSearch } from "lucide-react";
import type { Stage } from "../decision-api";

const stages = [
  { id: "analyze", title: "Analyze", description: "Identify the goal and constraints", Icon: ScanSearch },
  { id: "plan", title: "Plan", description: "Develop workable approaches", Icon: GitBranch },
  { id: "evaluate", title: "Evaluate", description: "Compare costs and trade-offs", Icon: ArrowLeftRight },
  { id: "report", title: "Report", description: "Write the final recommendation", Icon: FileText },
] as const;

export default function AgentProgress({ stage, done, running }: { stage: Stage | null; done: boolean; running: boolean }) {
  const active = stages.findIndex(item => item.id === stage);
  return <aside className="pipeline" aria-label="Orchestration pipeline">
    <div className="pipeline-heading"><h2>Agent pipeline</h2><p>Four steps from brief to recommendation.</p></div>
    <ol aria-live="polite">
      {stages.map(({ id, title, description, Icon }, index) => {
        const status = done || (running && index < active) ? "complete" : running && index === active ? "running" : "waiting";
        return <li key={id} data-status={status}>
          <span className="stage-icon">{status === "complete" ? <Check size={18} aria-hidden="true" /> :
            status === "running" ? <LoaderCircle size={18} className="spin" aria-hidden="true" /> : <Icon size={18} aria-hidden="true" />}</span>
          <div><span>{title}</span><p>{description}</p></div>
          <small>{status === "complete" ? "Done" : status === "running" ? "Running" : "Waiting"}</small>
        </li>;
      })}
    </ol>
  </aside>;
}
