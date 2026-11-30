# Phase 0 (Foundation): checklist

Phase 0 is done when: **the app launches, connects and shows the shell; a ZPL test print works; a test workstation
installs and auto-updates from the share; the Baseline is applied with a clean schema comparison.**

Status legend: ✅ built in the solution · 🔲 to do on your network (needs the live DB, a printer or the share)

| # | Item | Status |
|---|---|---|
| 1 | Solution, five projects, central package versions | ✅ |
| 2 | DI host, Serilog rolling file, workstation settings outside the ClickOnce folder | ✅ |
| 3 | `ErpDbContext` + one configuration per table (15 tables) | ✅ rewritten from the live scaffold 2026-11-25 (step C done) |
| 4 | Startup gate: refuses to run if it can't connect, schema is out of date, or maintenance mode is on | ✅ |
| 5 | PrinterService (raw winspool), PrinterResolver (logical printer → workstation map → default) | ✅ |
| 6 | SoundService + good/warning/error .wav files | ✅ |
| 7 | ScanBox control, ScanWorkflowEngine + about 70 unit test cases | ✅ |
| 8 | Home window shell (menu bar, scan bar, status bar) | ✅ |
| 9 | ClickOnce publish profile | ✅ needs the UNC path and certificate (step F) |
| 10 | Schema reconciliation, Baseline, mark applied | ◐ step C done; step D (Baseline + snapshot comparison) next |
| 11 | Test label prints on a real Zebra | 🔲 step E |
| 12 | Install + auto-update on a test workstation | 🔲 step F |
| 13 | tblErrorLog Serilog sink | ✅ written 2026-11-30 (background, never blocks; switch `ErrorLog:WriteToDatabase`); verify on site in step E |
| 14 | Code on GitHub (`joedavis01/SafeHavenErp`) | ✅ pushed 2026-11-30 |

---

## A. Open and build

1. Install the **.NET 10 SDK** (comes with VS 2026's ".NET desktop development" workload) and **SQL Server Express LocalDB** (VS installer → Individual components).
2. Clone the repo: `git clone https://github.com/joedavis01/SafeHavenErp.git C:\Claude\ERP_WPF`, then open `Durablast.Erp.sln`.
3. Build → Rebuild Solution. NuGet restores the packages in `Directory.Packages.props`. If VS offers newer 10.0.x patch versions, update them there (one place for all projects).
4. Test → Run All Tests. Everything should pass (scan engine, parser, normalizer, printer resolver, ZPL templates, settings parsing).
5. Commit and push anything you change (`git pull` first when you switch computers).

## B. Workstation settings (dev PC first)

1. Copy `docs\appsettings.workstation.example.json` to `%LocalAppData%\DurablastERP\appsettings.workstation.json`.
2. Set `ConnectionStrings:Erp` to the **test copy** of the database (not production) and map `"Shop Zebra"` to this PC's Zebra driver name.
3. In VS pick the launch profile **"Durablast ERP (workstation settings)"**. The "(Development)" profile uses LocalDB instead.

> Running now (before step D) shows *"The database needs an update"* only after a Baseline exists. Before the Baseline,
> the app starts against the test copy and the status bar shows the server and database.

## C. Reconcile the configurations with the real schema

1. Scaffold the test copy as a reference: `.\tools\Scaffold-Reference.ps1 -Server "<server\instance>" -Database "<test db>"`.
2. Run `database\checks\SchemaSnapshot.sql` on the test copy and save the three result sets.
3. Run `database\checks\Check-OrderDetailEtaColumn.sql` (plan §2 bug #1).
4. Go through every `// VERIFY` in `src\Durablast.Erp.Data\Configurations`:
   - column names, `HasMaxLength`, nullability (`IsRequired()` for NOT NULL text), numeric types (`float` → `double`, `money` → `decimal` + `HasColumnType("money")`), `bit` → `bool`;
   - **default constraints** → `HasDefaultValueSql("((0))")` exactly as the snapshot shows them;
   - **non-PK indexes** → `HasIndex(...).HasDatabaseName("...")`, including the redundant ones for now (they're dropped post-cutover);
   - **SSMA_TimeStamp**: `MapSsmaTimestamp` only on the tables listed in result set 4.
   - **Status 2026-11-25:** done from the scaffold of `DBErp`. Every `// VERIFY` is gone.
5. **Easiest path:** send the `scaffold-reference` folder and the snapshot output to Claude in this project, and the configurations come back corrected.

## D. Baseline migration and the real drift check

`dotnet ef migrations add DriftCheck` only compares the model with the last migration snapshot, so it can't prove the
configuration matches the live database. The check that does is comparing schema snapshots:

```powershell
cd C:\Claude\ERP_WPF
dotnet tool install --global dotnet-ef      # once (or: dotnet tool update --global dotnet-ef)

# 1. Create the Baseline (no database needed)
dotnet ef migrations add Baseline --project src\Durablast.Erp.Data --startup-project src\Durablast.Erp.Data

# 2. Build a fresh LocalDB database (DurablastErp_Dev) from the migrations only
dotnet ef database update --project src\Durablast.Erp.Data --startup-project src\Durablast.Erp.Data
```

3. Run `SchemaSnapshot.sql` (4 result sets: columns, indexes, foreign keys, SSMA_TimeStamp tables) on `(localdb)\MSSQLLocalDB` / `DurablastErp_Dev` and compare with the live/test copy's output
   (paste both into Excel side by side, or save as text and use VS → *Compare Files*). They must be **identical**.
   Any difference: fix the configuration, delete the Baseline migration files, repeat from 1.
   One difference is acceptable: a live FK marked `NOT TRUSTED` (created WITH NOCHECK by SSMA). It means some rows may break the FK; note it for the orphan check in that table's phase.
4. When identical, copy `database\scripts\MarkBaselineApplied.template.sql` to `database\scripts\<date>_MarkBaselineApplied.sql`,
   fill in the migration ID and EF version, run it on the **test copy**, open Access and check it still opens and saves.
5. Start the app against the test copy: it must start (no "needs an update" message).
6. Run the same script on **production** in SSMS. Commit: "Phase 0: Baseline".

**Access impact:** none. The only change to the live database is the new `__EFMigrationsHistory` table, which Access doesn't link.

## E. Shell walkthrough (keyboard and scanner only)

- [ ] App opens in ≤ 1 s after the DB check; the scan box has focus.
- [ ] Status bar shows server / database, version, `Shop Zebra: <driver name>`.
- [ ] Scan an item barcode → green flash + good sound, "Code: …" shown, text selected for the next scan.
- [ ] Scan `QTY5`, `ACCEPT`, `CLEAR` command barcodes → shown as commands. `QTY5000` → red + error sound.
- [ ] If the scanner adds a prefix/suffix, set it in the workstation file; the status bar says "prefix/suffix removed".
- [ ] Ctrl+Shift+T prints the test label on the Zebra (barcode TEST-0001 scans back as a code).
- [ ] Unmap the printer → Ctrl+Shift+T says which logical printer isn't set up; nothing prints elsewhere silently.
- [ ] F2 / Esc return to the scan box from the menu; F5 rechecks the database.
- [ ] Unplug the network (or use a wrong server name) → startup shows one plain sentence and the log has the details (`%LocalAppData%\DurablastERP\logs`).
- [ ] Help → **Write test error to log** → the status bar confirms, the log file has the error, and a few seconds later `SELECT TOP 5 * FROM tblErrorLog ORDER BY ErrorLogId DESC` shows a row with ModuleName `Durablast.Erp.Wpf.ViewModels.MainViewModel` and your computer name.
- [ ] Set `MaintenanceMode` to True in tblAppSettings on the test copy → the app refuses to start. (If it starts anyway, the tblAppSettings column names in `AppSettingConfiguration` are still wrong; check the log.)

## F. ClickOnce to the share

1. Pick the share and replace `\\SERVER\Share\DurablastERP\` in `Properties\PublishProfiles\ClickOnceShare.pubxml` (both places). UNC, not a drive letter.
2. Create the certificate: `.\tools\New-ClickOnceCertificate.ps1 -OutputFolder "<safe folder outside the repo>"`. In Publish → Settings tick *Sign the ClickOnce manifests* and select the `.pfx`.
3. Put the `.cer` on each test workstation (Group Policy, or `tools\Install-ClickOnceCertificate.ps1` as admin).
4. Right-click `Durablast.Erp.Wpf` → Publish → **ClickOnceShare** → Publish.
5. On a test workstation: run `setup.exe` from the share (installs the .NET 10 Desktop Runtime if missing), create its `appsettings.workstation.json`, start the app.
6. Publish again (revision auto-increments). Restart the app on the workstation: it must update **before** starting, and Help → About shows the new version.
7. Tag the commit `v0.1.0.<revision>` and fill in the date in `docs\release-notes.md`.

## Deferred out of Phase 0 (on purpose)

- **Window size/position memory**: comes with `UserPreferences` in Phase 1, alongside the other remembered choices.
- **Maintenance-mode kick-out timer** (Access closes open sessions): Phase 1. Phase 0 blocks new starts only.
- **Repositories / unit of work**: added with the first real feature (Phase 1 item lookup), so they're shaped by real queries.
