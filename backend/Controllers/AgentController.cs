using System.Text.Json;
using Backend.Models;
using Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Backend.Controllers;

[ApiController]
[Route("api/agents")]
public sealed class AgentsController(DecisionPipeline pipeline, DecisionRunStore store, ILogger<AgentsController> logger)
    : ControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string DatabaseError = "Decision history is unavailable. Initialize SQL Server and check the database connection.";

    [HttpGet("mode")]
    public IActionResult Mode() => Ok(new { mode = pipeline.Mode });

    [HttpPost("run")]
    public async Task<ActionResult<AgentResponse>> Run(AgentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var report = await pipeline.RunAsync(request.Query.Trim(), _ => Task.CompletedTask, cancellationToken);
            await store.SaveAsync(request.Query.Trim(), pipeline.Mode, report, cancellationToken);
            return Ok(report);
        }
        catch (PipelineException error) { return Problem(error.Message, statusCode: 502); }
        catch (SqlException error)
        {
            logger.LogWarning("Decision store error {ErrorNumber}", error.Number);
            return Problem(DatabaseError, statusCode: 503);
        }
    }

    [HttpPost("stream")]
    public async Task Stream(AgentRequest request, CancellationToken cancellationToken)
    {
        Response.ContentType = "application/x-ndjson; charset=utf-8";
        Response.Headers.CacheControl = "no-store";
        var query = request.Query.Trim();
        try
        {
            var report = await pipeline.RunAsync(query, stage => Send(new { type = "stage", stage }), cancellationToken);
            var run = await store.SaveAsync(query, pipeline.Mode, report, cancellationToken);
            await Send(new { type = "result", run });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (PipelineException error) { await Send(new { type = "error", message = error.Message }); }
        catch (SqlException error)
        {
            logger.LogWarning("Decision store error {ErrorNumber}", error.Number);
            await Send(new { type = "error", message = DatabaseError });
        }
        catch (Exception error)
        {
            logger.LogWarning("Pipeline failed with {ErrorType}", error.GetType().Name);
            await Send(new { type = "error", message = "The decision run failed. Check the AppHost logs and try again." });
        }

        async Task Send<T>(T data)
        {
            await Response.WriteAsync(JsonSerializer.Serialize(data, Json) + "\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }

    [HttpGet("runs")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        try { return Ok(await store.ListAsync(cancellationToken)); }
        catch (SqlException) { return Problem(DatabaseError, statusCode: 503); }
    }

    [HttpGet("runs/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var run = await store.GetAsync(id, cancellationToken);
            return run is null ? NotFound() : Ok(run);
        }
        catch (SqlException) { return Problem(DatabaseError, statusCode: 503); }
    }
}
