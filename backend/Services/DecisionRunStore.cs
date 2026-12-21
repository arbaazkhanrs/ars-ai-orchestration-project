using System.Data;
using System.Text.Json;
using Backend.Models;
using Microsoft.Data.SqlClient;

namespace Backend.Services;

public sealed record RunSummary(Guid Id, string Query, string Mode, DateTimeOffset CreatedAt);
public sealed record SavedRun(Guid Id, string Query, string Mode, DateTimeOffset CreatedAt, AgentResponse Report);

public sealed class DecisionRunStore(IConfiguration configuration)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<SavedRun> SaveAsync(string query, string mode, AgentResponse report, CancellationToken cancellationToken)
    {
        var run = new SavedRun(Guid.NewGuid(), query, mode, DateTimeOffset.UtcNow, report);
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.DecisionRuns (RunId, Query, Mode, CreatedAt, ReportJson)
            VALUES (@id, @query, @mode, @createdAt, @report);
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = run.Id;
        command.Parameters.Add("@query", SqlDbType.NVarChar, 4000).Value = query;
        command.Parameters.Add("@mode", SqlDbType.VarChar, 10).Value = mode;
        command.Parameters.Add("@createdAt", SqlDbType.DateTimeOffset).Value = run.CreatedAt;
        command.Parameters.Add("@report", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(report, Json);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return run;
    }

    public async Task<IReadOnlyList<RunSummary>> ListAsync(CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT TOP (25) RunId, Query, Mode, CreatedAt FROM dbo.DecisionRuns
            ORDER BY CreatedAt DESC, RunId DESC;
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<RunSummary>();
        while (await reader.ReadAsync(cancellationToken))
            rows.Add(new RunSummary(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetDateTimeOffset(3)));
        return rows;
    }

    public async Task<SavedRun?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT RunId, Query, Mode, CreatedAt, ReportJson FROM dbo.DecisionRuns WHERE RunId = @id;";
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        var report = JsonSerializer.Deserialize<AgentResponse>(reader.GetString(4), Json)
            ?? throw new InvalidOperationException("Saved report is empty.");
        return new SavedRun(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetDateTimeOffset(3), report);
    }

    private SqlConnection CreateConnection() => new(configuration.GetConnectionString("DecisionHistory")
        ?? throw new InvalidOperationException("DecisionHistory is not configured."));
}
