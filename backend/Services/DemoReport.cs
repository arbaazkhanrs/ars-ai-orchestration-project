using Backend.Models;

namespace Backend.Services;

internal static class DemoReport
{
    public static AgentResponse Build(string query) => new()
    {
        Analysis = new AnalysisResult
        {
            Goal = query,
            Context = "This example shows how the workspace documents a decision. It uses a fixed report about scheduling background work.",
            Constraints = ["Small operations team", "Two-week pilot", "Reversible rollout"]
        },
        Planning = new PlanningResult
        {
            Approaches = [
                new() { Title = "Managed job queue", Description = "A managed queue holds jobs until a dedicated worker picks them up." },
                new() { Title = "Database-backed worker", Description = "A worker claims pending jobs from a table in the existing database." },
                new() { Title = "Scheduled batch job", Description = "A scheduled worker processes groups of work at fixed intervals." }
            ],
            Strategies = ["Choose one pilot workflow", "Compare latency and failures", "Review before expanding"]
        },
        Evaluation = new EvaluationResult
        {
            Evaluations = [
                new() { Option = "Managed job queue", Pros = ["Built-in retries and visibility", "Independent worker scaling"], Cons = ["New service to configure"], Complexity = "Moderate", CostEstimation = "Pay per operation", Maintainability = "Clear operational boundaries" },
                new() { Option = "Database-backed worker", Pros = ["Uses existing infrastructure", "Simple initial deployment"], Cons = ["Polling adds load to the database"], Complexity = "Low initially", CostEstimation = "Existing database capacity", Maintainability = "Needs careful job-claiming logic" },
                new() { Option = "Scheduled batch job", Pros = ["Predictable execution windows"], Cons = ["Queued work waits for the next run"], Complexity = "Low", CostEstimation = "Limited compute time", Maintainability = "Simple for regular workloads" }
            ]
        },
        Recommendation = new RecommendationResult
        {
            RecommendedOption = "Managed job queue",
            ExecutiveSummary = "Pilot a managed queue for one workflow. Measure wait time, retry rates, and operator effort before expanding.",
            Reasoning = "A queue provides retry visibility and keeps background traffic away from the application database. A short pilot gives the team enough evidence to decide whether the added service is worth maintaining.",
            Confidence = 82
        }
    };
}
