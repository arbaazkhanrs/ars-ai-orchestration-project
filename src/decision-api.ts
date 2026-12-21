export type Stage = "analyze" | "plan" | "evaluate" | "report";
export type Mode = "Demo" | "Gemini";

export interface Report {
  analysis: { goal: string; context: string; constraints?: string[] | null };
  planning: { approaches?: { title: string; description: string }[] | null };
  evaluation: {
    evaluations?: {
      option: string;
      pros?: string[] | null;
      cons?: string[] | null;
      complexity: string;
      costEstimation: string;
      maintainability: string;
    }[] | null;
  };
  recommendation: { recommendedOption: string; confidence: number; executiveSummary: string; reasoning: string };
}

export interface RunSummary {
  id: string;
  query: string;
  mode: Mode;
  createdAt: string;
}

export type SavedRun = RunSummary & { report: Report };
type StreamEvent =
  | { type: "stage"; stage: Stage }
  | { type: "result"; run: SavedRun }
  | { type: "error"; message: string };

async function errorFor(response: Response) {
  const data = await response.json().catch(() => null);
  return new Error(data?.detail || data?.message || "The server could not complete the request.");
}

async function get<T>(path: string, signal?: AbortSignal): Promise<T> {
  const response = await fetch("/api/agents" + path, { signal });
  if (!response.ok) throw await errorFor(response);
  return response.json() as Promise<T>;
}

export const getMode = (signal?: AbortSignal) => get<{ mode: Mode }>("/mode", signal);
export const getRuns = (signal?: AbortSignal) => get<RunSummary[]>("/runs", signal);
export const openRun = (id: string) => get<SavedRun>("/runs/" + encodeURIComponent(id));

export async function runDecision(query: string, onStage: (stage: Stage) => void, signal: AbortSignal): Promise<SavedRun> {
  const response = await fetch("/api/agents/stream", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ query }),
    signal,
  });
  if (!response.ok) throw await errorFor(response);
  if (!response.body) throw new Error("The server returned no report.");
  const reader = response.body.pipeThrough(new TextDecoderStream()).getReader();
  let pending = "";
  let report: SavedRun | undefined;

  function consume(line: string) {
    if (!line.trim()) return;
    const event = JSON.parse(line) as StreamEvent;
    if (event.type === "stage") onStage(event.stage);
    if (event.type === "error") throw new Error(event.message);
    if (event.type === "result") report = event.run;
  }

  try {
    while (true) {
      const { value, done } = await reader.read();
      if (done) break;
      const lines = (pending + value).split("\n");
      pending = lines.pop() ?? "";
      lines.forEach(consume);
    }
    consume(pending);
  } finally {
    await reader.cancel().catch(() => {});
    reader.releaseLock();
  }
  if (!report) throw new Error("The run ended before a report was saved.");
  return report;
}
