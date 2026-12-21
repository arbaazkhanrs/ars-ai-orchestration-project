using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);
var api = builder.AddDotnetProject("api", "../backend/backend.csproj",
        options => options.LaunchProfileName = "http")
    .WithHttpHealthCheck("/health");

if (builder.Configuration["ConnectionStrings:DecisionHistory"] is { Length: > 0 })
    api.WithReference(builder.AddConnectionString("DecisionHistory"));

if (builder.Configuration["Orchestrator:Mode"] is { Length: > 0 } mode)
    api.WithEnvironment("Orchestrator__Mode", mode);

if (builder.Configuration["Gemini:Model"] is { Length: > 0 } model)
    api.WithEnvironment("Gemini__Model", model);

if (builder.Configuration["GEMINI_API_KEY"] is { Length: > 0 } key)
{
    builder.Configuration["Parameters:gemini-api-key"] = key;
    api.WithEnvironment("GEMINI_API_KEY", builder.AddParameter("gemini-api-key", secret: true));
}

builder.AddJavaScriptApp("ui", "..", runScriptName: "dev")
    .WithNpm(installCommand: "ci")
    .WithHttpEndpoint(env: "PORT")
    .WithEnvironment("ORCHESTRATOR_API_URL", api.GetEndpoint("http"))
    .WaitFor(api);

builder.Build().Run();
