# Durablast ERP

WPF / .NET 10 replacement for the Durablast Access front end (`pbERP_FE_Dev.accdb`), on the same SQL Server database.

- **Rules and standards:** `CLAUDE.md` (also the claude.ai Project doc *Durablast-ERP-Project-Instructions.md*)
- **Scope, screens, phases, decisions:** claude.ai Project doc *Access-to-WPF-Conversion-Plan.md*
- **Current phase:** 0 (Foundation). What's left is in `docs\Phase0-Checklist.md`.

## Layout

| Folder | What |
|---|---|
| `src\Durablast.Erp.Domain` | Entities, enums, constants (no EF/WPF) |
| `src\Durablast.Erp.Data` | `ErpDbContext`, one configuration per table, migrations |
| `src\Durablast.Erp.Services` | Scan engine, printing, settings, database status |
| `src\Durablast.Erp.Wpf` | Host, windows, view models, ScanBox, ClickOnce profile |
| `tests\Durablast.Erp.Tests` | xUnit tests |
| `database\checks` | Read-only check queries (schema snapshot, orphan checks) |
| `database\scripts` | Migration scripts as run, dated |
| `tools` | Scaffold reference, ClickOnce certificate scripts |
| `docs` | Checklists, release notes, workstation settings example |

## Quick start

1. Open `Durablast.Erp.sln` in Visual Studio 2026, build, run the tests.
2. Copy `docs\appsettings.workstation.example.json` to `%LocalAppData%\DurablastERP\appsettings.workstation.json` and point it at the **test** database.
3. Run with the "Durablast ERP (workstation settings)" launch profile.

Never point development at production. Schema changes reach production only as reviewed scripts in `database\scripts`.
