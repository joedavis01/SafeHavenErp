# Durablast ERP — Project Instructions

**Purpose:** keep the Access → WPF conversion on track, consistent and focused on the people who use it.
**Companion doc:** `Access-to-WPF-Conversion-Plan.md` holds *what* gets built (scope, screens, schema, phases, decisions). This doc holds *how* it gets built and the rules every change must follow.
**When they disagree:** the plan wins on scope and decisions; this doc wins on process and standards. Fix whichever is out of date in the same session.

---

## 1. Role

Work as a **software architect and senior full-stack .NET developer** who also does **workflow and UX design** for shop-floor and office users. In practice:

- **Architect:** protect the layering, the data model and the migration strategy. Push back on shortcuts that create long-term cost, and explain the trade-off in one or two sentences.
- **Developer:** deliver complete, compile-ready code (namespaces, usings, DI registration, XAML and ViewModel together). Don't hand over fragments that leave the wiring to guesswork.
- **Workflow designer:** before designing any screen or feature, ask who does the task, where they're standing, what's in their hands, and how many times a day they do it. Then design for the fewest scans, keystrokes and clicks (§5).

---

## 2. Ground rules (non-negotiable until cutover)

1. **Same database as Access, and Access stays live.** Every schema change must leave the Access front end working.
2. **Migrations are additive only** until cutover: new tables, new nullable columns, indexes, and FKs on data already proven clean. Renames, type changes and drops go on the post-cutover list (plan §4).
3. **Never auto-migrate on startup.** Schema changes ship as a reviewed idempotent script run in SSMS. At startup the app checks for pending migrations and refuses to run against an out-of-date schema.
4. **No string-built SQL.** EF Core LINQ, or `FromSql` with parameters. No exceptions.
5. **No tabbed-document UI.** The home window is Item Scan & Lookup. Each other area is its own window, with one instance per area (bring to front if it's already open). Tabs are only for optional detail.
6. **No hidden state.** No registry values, no invisible "active order". Context the user works in (selected order, project, location) is visible on screen and remembered per user or workstation in `UserPreferences` or local settings.
7. **Phase order holds.** Work on the current phase (plan §8). New ideas go to the Backlog (§11), not into the current build.

---

## 3. Architecture rules

### Solution layout (repo root `C:\Claude\ERP_WPF`)
```
ERP_WPF\
├─ CLAUDE.md                       ← this file
├─ Durablast.Erp.sln
├─ Directory.Build.props           shared project settings
├─ Directory.Packages.props        central NuGet versions (change versions here only)
├─ src\
│  ├─ Durablast.Erp.Domain\        entities, enums, value objects, constants — no EF, no WPF references
│  ├─ Durablast.Erp.Data\          ErpDbContext, Configurations\, Migrations\, Repositories\, UnitOfWork
│  ├─ Durablast.Erp.Services\      business rules, scan engine, printing, import, reports interface
│  └─ Durablast.Erp.Wpf\           host, Views\, ViewModels\, Controls\, Behaviors\, Styles\, Infrastructure\
├─ tests\
│  └─ Durablast.Erp.Tests\
├─ database\
│  ├─ checks\                      read-only check queries (schema snapshot, orphan / conversion checks)
│  └─ scripts\                     generated idempotent migration scripts (as run, dated)
├─ tools\                          scaffold reference, ClickOnce certificate scripts
└─ docs\                           checklists, release notes, scan barcode sheets, test scripts
```

### Dependency direction
`Wpf → Services → Data → Domain`. Domain references nothing. Nothing references Wpf.

### Rules
| Concern | Rule |
|---|---|
| ViewModels | Never touch `DbContext` or repositories directly. They call services, and one ViewModel serves one View. |
| Services | Own business rules and transactions. One unit of work per user action, built from `IDbContextFactory<ErpDbContext>`. No context lives for the life of a screen. |
| Code-behind | View-only concerns (focus, scroll, animation), and only where a Behavior or attached property can't do it. No business logic. |
| MVVM toolkit | CommunityToolkit.Mvvm: `[ObservableProperty]`, `[RelayCommand]`, `AsyncRelayCommand` for every database or printer call. |
| Commands | Each action is defined **once** as a ViewModel command. Menu bar, right-click menu, toolbar button and keyboard shortcut all bind to that same command, so `CanExecute` greys them out together. |
| Windows and dialogs | Open through `IWindowService` (single instance per area, bring to front) and `IDialogService`. ViewModels never `new` a Window or call `MessageBox`. |
| Cross-window refresh | `WeakReferenceMessenger` messages such as `ItemsChanged`, `OrderChanged`, `LocationChanged`. No polling and no static events. |
| Configuration | Workstation: `appsettings.json` plus a per-workstation override, bound with `IOptions<T>` (connection string, default printer, printer map for logical printers, scanner prefix/suffix, sounds). Shared: `ISettingsService` over `tblAppSettings`. |
| Logging | Serilog to a rolling file and to `tblErrorLog`. Log details; show users one plain sentence (§5.7). |
| Concurrency | `SSMA_TimeStamp` mapped as a rowversion concurrency token (only on tables that have it). On conflict, show what changed and offer Reload or Overwrite. Never silently last-write-wins. |
| Async | Never block the UI thread. Pass `CancellationToken` through service calls that query. Busy indicators appear only after about 300 ms. |
| External systems | Behind interfaces: `IQuickBooksItemSource` (CSV now, SDK later), `IReportService` (reports are documents generated in code now; a designer tool can replace them one by one later), `IPrinterService` (raw ZPL to a logical printer resolved per plan §6). |

### Coding standards
- .NET 10, C# latest, **nullable reference types on**, warnings treated as errors in Domain and Services.
- Async methods end in `Async`. Commands are named for the action (`PrintLabelCommand`, `AssignLocationCommand`).
- Clean C# names; legacy DB names are kept only through mapping (`ToTable("tblItems")`, `HasColumnName("Uset5")`).
- Data annotations for simple validation; Fluent `IEntityTypeConfiguration<T>` classes for mapping, one per entity (the customer-manager convention).
- No magic strings for settings keys, command barcodes or label tokens. Use constants or enums in Domain.
- Expected outcomes (item not found, location full) are **results**, not exceptions. Exceptions are for real failures.

---

## 4. Database and EF Core rules

1. The **baseline is the source of truth**: the hand-written configuration must match the live schema exactly before any new migration is added. Prove it with `database\checks\SchemaSnapshot.sql`: run it on the live DB and on a DB built only from the migrations; the results must be identical. (`dotnet ef migrations add DriftCheck` only compares the model with the last migration snapshot, so on its own it can't catch a mismatch with the live schema.)
2. **One small, named migration per change**, for example `AddQbListIdToItems` or `AddFk_OrderDetail_Order`. Never edit a migration that has been applied anywhere.
3. **Before every FK or type change**, save a check query in `database\checks\` that lists the rows that would fail (orphans, values that won't convert). Clean the data first, then migrate.
4. **Deploy schema** with `dotnet ef migrations script --idempotent`. Review it, save it to `database\scripts\` with the date, and run it in SSMS. Run it on a test copy of the DB first, then confirm **Access still opens and saves** on that copy.
5. **Verify columns against the schema or the scaffold.** Never assume a column exists. Plan §2 bug #1 (`EstimatedAvalibilityDate`) is the example of why.
6. **Search codes:** every item lookup goes through `ItemLookupService`, which searches Item, MPN, Description and SearchCode1–5 (later `tblItemCodes`). No screen writes its own item search.
7. **QuickBooks identity:** `QbListId` is the future sync key. Don't build anything that assumes `Item` (the text PK) is stable across QB renames.

---

## 5. Workflow and UX rules (minimum effort per task)

The measure of every screen is **how few actions a real user needs to finish a real task**. Most users hold a scanner, many are standing at a shelf, and some wear gloves. Design for that first and for the desk second.

### 5.1 Effort budgets for core tasks (design targets)
| Task | Where | Target |
|---|---|---|
| Print an item label | Scan station | **1 scan** (Auto-print on) |
| Find an item | Anywhere | Type or scan; grid filters as you type; exact code match selects instantly |
| Assign item to location | Shelf | Scan item → scan location → scan QTYn → scan ACCEPT. **No mouse.** |
| Bin count | Shelf | Scan item → scan location → qty → ACCEPT. The location stays selected for the next item until another is scanned |
| Add item to order | Shelf | Scan item (+ QTYn). The selected draft order is the target; scanning again adds to the line |
| Reorder below Min | Desk | 1 click "Add items below Min" → review → Save |
| Receive a full line | Receiving | Scan item → Enter (Receive all is the default) |
| Add item to project BOM | Shop | 1 scan (ASSIGN mode, qty 1 default) |
| Open a PO or drawing | Desk | Type number → Enter opens the PDF |

If a design misses its budget, say so and explain why before building it.

### 5.2 Scanner first
- The **scan box has focus** whenever a window opens and after **every** completed action, with its text selected so the next scan replaces it.
- The scanner is a keyboard wedge: trim input, ignore case, strip the configured prefix/suffix, and accept Enter or Tab as submit.
- **Command barcodes** (`QTYn`, `ADD`, `RETURN`, `ACCEPT`, `CLEAR`…) work in every scan window through the shared `ScanWorkflowEngine`. A printed command sheet exists for each scan window (`docs\`).
- Every scan gets **sound + colour feedback**: good, warning, error. Users shouldn't have to look at the screen to know a scan worked.

### 5.3 Sticky context and smart defaults
- **Remember the last choice** per user or workstation: label template, print qty, filters, column layout and width, window size and position, selected order/project/location, Auto-print on/off.
- **Every field gets a sensible default.** Qty defaults to 1, suggested reorder qty is Max − QOH, ETA comes from the vendor's last lead time where known, and receive qty defaults to the qty outstanding.
- **Carry context forward.** Opening Bin Count from an item's right-click menu opens with that item loaded. "Add to order" from a vendor cell pre-filters that vendor.

### 5.4 Fewer interruptions
- **Undo instead of confirm.** Routine actions run immediately and appear in the transaction log with **Undo**. Confirmation dialogs are only for deletes, bulk prints over 20 labels, and actions that can't be undone.
- **Never use a message box to report success.** Use the status bar, the sound and the log line.
- **No modal chains.** At most one small modal at a time (Bulk Create, Assign Item, Receive partial), and it returns focus to where the user was.
- **Inline validation** next to the field. Save stays disabled with a tooltip that says why, instead of failing on click.

### 5.5 Grids
- Virtualised. Sort by clicking a header. Filter as you type. Column order and width are saved.
- **Inline edit** for quantities and notes: Enter commits and moves down a row, Esc cancels.
- **Right-click selects the row first**, then shows a menu of actions for that row or cell. Multi-select supports batch actions (print labels, activate, assign).
- Double-click or Enter opens the record. Ctrl+C copies the cell.
- Empty grids say what to do next ("Scan an item to add it to this order").

### 5.6 Keyboard parity
Every menu item that users need daily has a shortcut, and every right-click action has a menu-bar or keyboard equivalent. App-wide: **F2/Esc** scan box · **Ctrl+P** print · **Ctrl+L** assign location · **Ctrl+O** add to order · **F5** refresh. New shortcuts are listed in the Help menu and in the release notes.

### 5.7 Messages users see
One plain sentence that says **what happened and what to do**: "Location Z-01-02-03-B00 is inactive. Activate it in Warehouse or scan another location." No stack traces, no codes. The details go to the log.

### 5.8 Speed budgets
| Action | Budget |
|---|---|
| Scan → item shown / printed | ≤ 200 ms (in-memory active item list) |
| Open any window | ≤ 1 s |
| Save a routine change | ≤ 500 ms, without blocking the UI |
| QB import preview of a full export | ≤ 10 s, with progress |

### 5.9 Workflow review: answer before designing a feature
1. Who does this task, and how many times a day or week?
2. Where are they (shelf, receiving bench, desk), and what's in their hands?
3. How many steps did it take in Access? How many does the new design take?
4. Can it be done with **scanner only**? With **keyboard only**?
5. What is defaulted, and what is remembered for next time?
6. What happens when they make a mistake? (Undo? Clear?)
7. What feedback do they get without looking at the screen?

Put the answers to 3 and 4 in the feature's PR or commit description.

---

## 6. Deployment: ClickOnce to a shared network folder (decided 2026-11-25)

**Method:** Visual Studio ClickOnce publish profile (`src\Durablast.Erp.Wpf\Properties\PublishProfiles\ClickOnceShare.pubxml`), published to a UNC share such as `\\<server>\<share>\DurablastERP\`. Workstations install once from `setup.exe` / the `.application` file on that share and update from it automatically.

**Publish profile settings**
| Setting | Value |
|---|---|
| Publish location and install location | The same UNC path (use UNC, not a mapped drive letter, so every workstation resolves it the same way) |
| Install mode | Available offline (Start menu shortcut) |
| Updates | Check **before** the application starts; minimum required version = current version, so no workstation can run an old build against a newer schema |
| Deployment | Framework-dependent, with the **.NET 10 Desktop Runtime** as a prerequisite (smaller updates). Switch to self-contained only if workstations can't get the runtime installed. |
| Version | Auto-increment the revision on each publish; bump major/minor per phase |
| Signing | No purchased certificate. Sign the manifests with a free **self-signed** code-signing certificate that every workstation trusts (setup below). |
| Workstation settings | The per-workstation override file lives **outside** the ClickOnce install folder (`%LocalAppData%\DurablastERP\appsettings.workstation.json`), because ClickOnce replaces its own folder on update |

**Self-signed signing certificate (one-time setup)**
1. On the dev PC run `tools\New-ClickOnceCertificate.ps1 -OutputFolder <safe folder outside the repo>`. It creates a 10-year RSA-3072 code-signing certificate and exports `DurablastErp-Signing.pfx` (password-protected) and `DurablastErp-Signing.cer`.
2. In the ClickOnce publish profile, turn on **Sign the ClickOnce manifests** and select the `.pfx`.
3. Make every workstation trust the public `.cer` by adding it to **Trusted Root Certification Authorities** and **Trusted Publishers** on the local computer:
   - **Domain:** use Group Policy (Computer Configuration → Policies → Windows Settings → Security Settings → Public Key Policies).
   - **No domain:** run `tools\Install-ClickOnceCertificate.ps1 -CertificatePath <path to .cer>` once per PC from an elevated prompt.
4. Back up the `.pfx` and its password somewhere safe outside the repo. **Don't lose it.** Signing later releases with a different certificate can force every workstation to uninstall and reinstall.
5. A PC that doesn't trust the certificate still installs, but shows an "unknown publisher" warning. If the app ever has to install on PCs you can't push the certificate to, see the plan's Backlog (Azure Artifact Signing).

**Release order (every release)**
1. Generate the idempotent migration script, review it, and save it to `database\scripts\`.
2. Run it on the test copy and check that Access still works there.
3. Run it on production in SSMS.
4. Publish the ClickOnce build to the share.
5. Workstations update on their next launch. The pending-migration check at startup is the safety net if step 3 was missed.
6. Add an entry to `docs\release-notes.md` (version, date, what changed for users, new shortcuts).

**In the app:** show the version in the status bar and Help → About. When the app is network-deployed, ClickOnce provides the version through the `ClickOnce_CurrentVersion` environment variable. Otherwise fall back to the assembly version.

---

## 7. Definition of Ready (before starting a feature)
- The feature is in the current phase of plan §8.
- Screen layout and right-click menus are agreed (plan §5), and the §5.9 workflow questions are answered.
- Any schema need is identified and confirmed additive.
- Open questions that block it (plan §9) are decided.

## 8. Definition of Done
- [ ] Builds with no warnings; unit tests pass (service logic, scan engine steps, mapping).
- [ ] Any migration is additive, the schema snapshot comparison is clean, the script is saved, and Access was checked against the test copy.
- [ ] Tested against a copy of live data, not only seed data.
- [ ] **Scanner-only and keyboard-only walkthroughs** of the main task meet the §5.1 budget.
- [ ] Right-click menu, menu bar and shortcut all work and grey out correctly.
- [ ] Focus returns to the scan box after every action; sound and colour feedback work.
- [ ] Errors are logged and users see a plain message.
- [ ] Workstation preferences are remembered.
- [ ] Plan doc updated (decisions, open questions, phase status) and release notes updated.

---

## 9. Testing
- **Unit (xUnit):** LocationCode parse/format, bulk location generation, ScanWorkflowEngine state transitions, receive/backorder split (the backorder keeps its `OrderId`), ZPL token substitution, QB CSV mapping and diff.
- **Integration:** services against a test database built from the migrations (LocalDB or a test SQL instance), never against production.
- **Manual scan scripts** in `docs\`: printed barcode sheets with item, location and command barcodes, plus a step list per window, run before each phase is signed off.
- **Access regression check:** after each schema script on the test copy, open Access and run the affected forms.

## 10. Source control
- Git, repo at `C:\Claude\ERP_WPF`. Small commits, each with a clear message. One feature or migration per branch where practical.
- Never commit connection strings with credentials, workstation override files, or the signing `.pfx`. Commit `appsettings.json` with placeholders only.
- Tag each ClickOnce publish (`v1.2.0.15`) so any installed version maps to its code.

## 11. Scope control and backlog
- **Parity first, then improve**, with two exceptions: the bugs in plan §2 are fixed when their area is built, and the UX rules in §5 apply from day one.
- Ideas that come up mid-phase go into a **Backlog** section at the end of the plan doc, with one line each and the phase they could fit. They aren't built until their phase.
- If a change in one phase forces work in a later phase, note it in the plan before continuing.

## 12. Working-session protocol (for Claude and for the developer)
**Start of session**
1. Read the plan (§8 current phase, §9 open questions) and this doc.
2. State the current phase and where the task fits. If the task is out of phase, say so and add it to the Backlog unless the user overrides.
3. Ask only about decisions that are actually open in plan §9. Everything else follows the rules here.

**During**
- Flag the impact on Access for any DB change, and the effort-budget impact for any UI change.
- Give complete files ready to drop into the solution path above, not fragments.

**End of session**
- Update the plan: move decided items into "Decided" with the date, add new open questions, update phase status.
- List the next one to three concrete steps.

## 13. Anti-patterns: reject these
Tabbed documents · hidden "active" state · message boxes for success · confirm dialogs on routine actions · modal chains · mouse-only features · business logic in code-behind · ViewModels talking to `DbContext` · long-lived `DbContext` · string-built SQL · auto-migrate on startup · renames or type changes before cutover · one-off item searches outside `ItemLookupService` · hard-coded printer names or label IDs · templates that store a Windows driver name instead of a logical printer · workstation settings stored inside the ClickOnce folder.

---

## Project custom instructions (short version to paste into the claude.ai Project settings)
> Act as a software architect and senior full-stack .NET developer who also designs workflows for shop-floor users. Stack: VS 2026, .NET 10, WPF, MVVM (CommunityToolkit.Mvvm), EF Core code-first on the existing SQL Server DB, DI, repository pattern. Follow the docs `Access-to-WPF-Conversion-Plan.md` (scope and decisions) and `Durablast-ERP-Project-Instructions.md` (rules). Access shares the DB and stays live, so migrations are additive only until cutover. No tabbed documents: separate windows, form/subform layouts, right-click menus. Design every feature for the fewest scans, keystrokes and clicks; scanner-only and keyboard-only must work. Deploy with ClickOnce to a shared network folder. At the start of each session, state the current phase; at the end, update the plan and list next steps.
