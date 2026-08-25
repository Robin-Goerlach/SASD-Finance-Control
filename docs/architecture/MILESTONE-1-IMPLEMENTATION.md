# SASD Finance Control – Milestone 1 Implementation

Status: Initial implementation  
Target: .NET 8 / Windows Forms

## Scope

Milestone 1 implements the application shell only. It deliberately does **not**
implement supplier persistence, banking import, contracts, purchase orders,
invoices or document storage yet.

Implemented foundation:

- complete Visual Studio solution with production and test projects
- Windows Forms executable host (`net8.0-windows`)
- explicit composition root in `Program.cs`
- dependency injection through `Microsoft.Extensions.DependencyInjection`
- typed, validated configuration
- documented configuration precedence
- per-user writable application directories
- structured JSONL logging through `ILogger<T>`
- top-level exception boundaries and startup fallback diagnostics
- optional single-instance guard (enabled by default)
- MVP-style shell navigation (`IMainView` + `MainPresenter`)
- dashboard without fabricated financial values
- placeholders for later roadmap modules
- xUnit tests for domain and presentation foundations
- architecture tests for dependency direction
- Windows-based GitHub Actions build/test workflow
- central package versions, shared build properties and `.editorconfig`

## Architecture boundary

Dependency direction remains:

```text
App / WinForms -> Application
App / WinForms -> Infrastructure
Infrastructure -> Application
Infrastructure -> Domain
Application -> Domain
Domain -> no higher SASD Finance Control layer
```

The UI is only a presentation/composition layer. Business rules must not be
implemented in WinForms event handlers.

## Runtime data directories

With the default configuration, writable files live under:

```text
%LOCALAPPDATA%\SASD\FinanceControl\
    data\
    logs\
    documents\
    backups\
```

Milestone 1 creates those directories but does not create a database or
financial documents.

## Configuration precedence

Later configuration sources override earlier ones:

1. `appsettings.json`
2. optional `appsettings.Local.json`
3. environment variables prefixed with `SASD_FINANCECONTROL_`

Example:

```text
SASD_FINANCECONTROL_FinanceControl__EnvironmentName=Test
```

`appsettings.Local.json` is intended for local machine overrides and should stay
outside Git version control. No passwords, banking credentials or other secrets
belong in either committed configuration or source code.

## Logging

Log files are newline-delimited JSON (`.jsonl`) and rotate by UTC calendar day:

```text
finance-control-YYYYMMDD.jsonl
```

Callers use the standard `ILogger<T>` abstraction. The small custom provider is
an implementation detail and can be replaced later without changing domain or
application logic.

## Single-instance decision

The desktop application runs as a single instance per Windows user session by
default. This is a defensive Milestone 1 decision that reduces the risk of two
processes writing to the same local data store. It can be disabled through
configuration if a later deployment model provides stronger concurrency control.

## Deferred but architecturally reserved

The following previously discussed feature is intentionally **not** implemented
in Milestone 1: allocation of individual invoice lines to projects, cost centers
or multiple allocation targets. The later invoice/accounting model should use a
separate allocation concept rather than hard-coding one project or one cost
center directly into a whole invoice. This keeps split allocations possible.

Likewise, supplier lifecycle management, contract lifecycle management,
procurement, invoice workflows, banking imports, document hashing and SQLite
persistence belong to their roadmap phases.

## Local verification

On a Windows development machine with the .NET 8 SDK:

```powershell
./scripts/build.ps1
./scripts/test.ps1
```

Or directly:

```powershell
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```
