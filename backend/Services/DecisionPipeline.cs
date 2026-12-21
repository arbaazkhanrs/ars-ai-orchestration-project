using Backend.Agents;
using Backend.Models;

namespace Backend.Services;

public sealed class DecisionPipeline(
    AnalyzerAgent analyzer,
    PlannerAgent planner,
    EvaluatorAgent evaluator,
    ReporterAgent reporter,
    IConfiguration configuration)
{
    public string Mode => string.Equals(configuration["Orchestrator:Mode"], "Gemini", StringComparison.OrdinalIgnoreCase)
        ? "Gemini" : "Demo";

    public async Task<AgentResponse> RunAsync(string query, Func<string, Task> step, CancellationToken cancellationToken)
    {
        var demo = Mode == "Demo";
        var sample = demo ? DemoReport.Build(query) : null;

        await step("analyze");
        var analysis = sample?.Analysis ?? await analyzer.RunAsync(query, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        await step("plan");
        var planning = sample?.Planning ?? await planner.RunAsync(analysis, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        await step("evaluate");
        var evaluation = sample?.Evaluation ?? await evaluator.RunAsync(planning, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        await step("report");
        var recommendation = sample?.Recommendation ?? await reporter.RunAsync(evaluation, cancellationToken);
        if (string.IsNullOrWhiteSpace(analysis.Goal) || string.IsNullOrWhiteSpace(recommendation.RecommendedOption) ||
            planning.Approaches is not { Count: > 0 } || evaluation.Evaluations is not { Count: > 0 })
            throw new PipelineException("The model returned an incomplete report. Try refining your question.");

        return new AgentResponse { Analysis = analysis, Planning = planning, Evaluation = evaluation, Recommendation = recommendation };
    }
}
