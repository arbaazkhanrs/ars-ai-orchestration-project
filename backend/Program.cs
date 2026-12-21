using Backend.Agents;
using Backend.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHttpClient<GeminiService>(client => client.Timeout = TimeSpan.FromSeconds(45))
    .RedactLoggedHeaders(_ => true);
builder.Services.AddScoped<AnalyzerAgent>();
builder.Services.AddScoped<PlannerAgent>();
builder.Services.AddScoped<EvaluatorAgent>();
builder.Services.AddScoped<ReporterAgent>();
builder.Services.AddScoped<DecisionPipeline>();
builder.Services.AddScoped<DecisionRunStore>();

var app = builder.Build();
app.UseExceptionHandler();
app.MapGet("/health", () => Results.Ok(new { status = "ready" }));
app.MapControllers();
app.Run();
