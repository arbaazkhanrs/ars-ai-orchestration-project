# AI Decision Orchestrator

Decision Desk is a local workspace for comparing technical decisions. Write a question with its constraints, follow the four agent stages, and review the recommendation and trade-offs. Completed reports are stored in SQL Server so you can reopen them from **History**.

## How it works

```mermaid
flowchart LR
    Developer --> Aspire["Aspire AppHost"]
    Aspire --> UI["React + Vite workspace"]
    Aspire --> API["ASP.NET Core API"]
    User["Decision maker"] --> UI
    UI -->|"Brief via Vite proxy"| API
    API --> Analyze --> Plan --> Evaluate --> Report
    Analyze & Plan & Evaluate & Report -. "Gemini mode" .-> Gemini["Gemini API"]
    Report -->|"Save completed run"| SQL[("SQL Server")]
    SQL -->|"History and saved reports"| API
    API -->|"Stream stage events and result"| UI
```

**Demo mode** is the default. It saves an illustrative report about background job scheduling, regardless of the brief, and makes no Gemini calls. Enable **Gemini mode** to generate a report specific to the brief.

## Local setup on Windows

### 1. Install prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) with the ASP.NET Core 10 runtime.
- [Node.js LTS](https://nodejs.org/en/download) with npm. Start a new terminal after installing Node.
- [SQL Server Express LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb) or a running SQL Server Express instance.
- Git. Visual Studio and SQL Server Management Studio are optional.

```powershell
git clone https://github.com/arbaazkhanrs/AI-Decision-Orchestrator.git
cd AI-Decision-Orchestrator
```

### 2. Set up the database

In Windows PowerShell from the repository root:

```powershell
& ".\migration scripts\Initialize-DecisionDatabase.ps1"
```

This uses `(localdb)\MSSQLLocalDB` and creates the `AIDecisionOrchestrator` database if needed. Rerunning it preserves existing decisions. The script sets `ConnectionStrings__DecisionHistory` for the current terminal.

For SQL Server Express, start **SQL Server (SQLEXPRESS)** in Windows Services and run:

```powershell
& ".\migration scripts\Initialize-DecisionDatabase.ps1" -ServerInstance 'localhost\SQLEXPRESS'
```

For manual setup, connect to the chosen instance in SSMS with **Windows Authentication**. Run `000-create-database.sql`, select `AIDecisionOrchestrator`, and run `001-create-decision-runs.sql` and `002-verify-decision-runs.sql`. For a different instance or database, set `ConnectionStrings__DecisionHistory` to the matching connection string before launching Aspire.

### 3. Start Aspire

In the same terminal:

```powershell
dotnet run --project AppHost/Orchestrator.AppHost.csproj
```

Open the dashboard URL printed in the terminal and click the **ui** resource. Aspire installs npm dependencies, starts the API and React, and configures the UI proxy. Run an example from the workspace and open **History** to confirm the report was saved.

If you prefer Visual Studio, open `Orchestrator.sln` and select **Orchestrator.AppHost** as the startup project. For a custom database or Gemini settings, start Visual Studio from a terminal with the desired environment variables.

### Enable live Gemini

Create a new key in [Google AI Studio](https://aistudio.google.com/api-keys) and provide it to the backend through the `GEMINI_API_KEY` environment variable or a local secret manager. In the terminal that has the secret set:

```powershell
$env:Orchestrator__Mode = 'Gemini'
dotnet run --project AppHost/Orchestrator.AppHost.csproj
```

Optionally set `Gemini__Model` to a model available to your Google project. Keep the key out of Git, logs, and all `VITE_` variables. This workspace is designed for local development. Live mode sends the brief and intermediate report sections to Gemini, and completed runs are saved to the configured database.

## Project layout

| Path | Responsibility |
| --- | --- |
| `src/` | Workspace, pipeline, decision report, and history UI |
| `backend/` | ASP.NET Core API, agent pipeline, Gemini integration, and history storage |
| `AppHost/` | Aspire orchestration |
| `migration scripts/` | Repeatable SQL Server setup and schema verification |

The optional legacy `server.ts` Node entry retains its one-shot endpoint. Use Aspire and the ASP.NET Core API for streamed progress and SQL Server history.

## Verify or troubleshoot

```powershell
dotnet build Orchestrator.sln
npm.cmd ci
npm.cmd run lint
npm.cmd run build
```

- **PowerShell blocks the initializer.** Use the SSMS steps, or allow locally authored scripts in the current terminal with `Set-ExecutionPolicy -Scope Process -ExecutionPolicy RemoteSigned`.
- **SQL connection or history errors.** Run the initializer for the intended instance and launch Aspire from that same terminal.
- **Port 5000 or dashboard port 15320 is busy.** Stop the other development run before starting the AppHost.
- **Gemini mode reports a configuration error.** Set the key in the backend environment, check the project's model access and quota, and restart Aspire. Demo mode works without a key.
