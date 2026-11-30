# Durablast ERP — Access → WPF / MVVM / EF Core Conversion Plan

Source: `pbERP_FE_Dev.accdb` text export (2026-11-24). Target: .NET 10, VS 2026, WPF + MVVM, EF Core (code-first migrations) on the existing SQL Server backend.

Rules, standards, UX effort budgets and the deployment procedure are in **`Durablast-ERP-Project-Instructions.md`** (also `C:\Claude\ERP_WPF\CLAUDE.md`). This plan holds scope, screens, schema, phases and decisions. A copy of this plan lives in the repo at `docs\Access-to-WPF-Conversion-Plan.md`; the claude.ai Project copy is the master.

---

## 1. What the Access app does today

| Area | Access objects | Purpose |
|---|---|---|
| Shell | frmStartup, frmMainMenu, frmReports, frmTimedMessage, modStartup, modMSSQL, modApplication, modApplicationMode | Startup checks, ODBC link refresh from a workstation INI, maintenance-mode kick-out timer, version/publish of the front end, menu |
| Items | frmItemManagement, modItem, modLabel, modPrinter | Scan/search an item (Item, MPN, Description, User1–5), show QB fields (QOH, Min/Max, Cost, Vendor), show locations, print ZPL labels to a Zebra |
| Warehouse | frmWarehouseManagement, frmWarehouseBulkLabel, frmWarehouseLocationAssignment, modWarehouse, modItemLocation | Location master (`Z-AA-BB-LL-B00` codes), bulk location generation, assign an item to a location with qty, location labels, max-locations-per-item rule |
| Inventory | frmInventoryManagement, frmInventoryBinCount, rptBinCountWorkSheet | Scanner workflow: ITEM → LOCATION → QTY → ACCEPT, which sets the qty at that location |
| Projects / BOM | frmProjectManager, frmBomManager, frmBillOfMaterials, modProject, rptProjectSheet, rptProjectBom | Projects (open/closed), scan items onto a project BOM in ASSIGN/RETURN mode with QTYn command barcodes, cost roll-up |
| Orders | frmOrderBuilder, frmOrderDetailManager, modOrderContext, rptOrderCommandWorkSheet, rptOrderReport | Scan items into the active order (Draft/Submitted); receive lines (adds to QOH; partial receipts split into a backorder line) |
| Documents | frmDocumentConsole, frmDocumentDatasheet, frmPurchaseOrderConsole, frmMechanicalDrawingConsole, frmPdfLoader, modDocuments | Index PDFs from configured folders (PO / mechanical drawing), search and open them |
| Labels | frmLabelEditor, tblLabels, tblLabelCategory | Stored ZPL templates with `{Token}` parameters, by category (Item, Bin, Shelf, Project, Text) |
| QB import | modInventory | CSV → XLSX → staging table → upsert into items (**unfinished**: it writes to `dbo_tblItems_Test`) |
| Plumbing | Module1, modUtilities, modSounds, modSourceControl, modTests | Error log table, scan sounds, source export |

### Tables (SSMA-migrated, `dbo.tbl*`)
`tblItems` (PK = `Item` text), `tblItemLocation`, `tblLocation`, `tblLoc` (legacy), `tblItemSerialnumbers`, `tblInventoryCount`, `tblProject` (PK = `ID` text), `tblBOM`, `tblOrder`, `tblOrderDetail`, `tblVendors`, `tblLabels`, `tblLabelCategory`, `tblPdfDocuments`, `tblAppSettings`, `tblErrorLog`.

Also in the database (from the scaffold, 2026-11-25), not mapped by the app: `tblQBItemsImport` and `tblQBVendorsImport` / `tblQBCustomerJobListImport` (QB import staging, revisit in Phase 6), `tblPriceList_Saginaw` (vendor price list), `USysApplicationLog` (Access system table). Database: `DBErp` on `planbserver\sqlexpress`.

### Live schema findings (scaffold, 2026-11-25)
The 15 mapped tables are now configured column-for-column from the scaffold. What differed from the Access export:
- **Foreign keys already exist (6):** BOM→Items, BOM→Project, ItemLocation→Items, ItemLocation→Location, ItemSerialnumbers→Items, OrderDetail→Order (ON DELETE SET NULL). There are **no indexes on FK columns** apart from ItemLocation(Item, LocationID).
- **`tblItems`** has more QB fields than the export showed: ActiveStatus (text, not a bit), Price, UM, PurchasingUM, UMSet, QOO (on sales order), QPO (on PO), IsSerialized, LastLabelPrinted, DateAdded/Modified, and **ShelfCount** (text). Per its column comment, ShelfCount is the real-time shelf quantity compared with QB's QOH, and all allocations use it. `DefaultLabel` is nvarchar(50), not an int.
- **`tblInventoryCount`** has no location column (Item, Qty, DateCount only).
- **`tblProject`** has no status column: closed = DateCompleted set. It also has DateStarted and Specifications.
- **`tblOrderDetail`** has no received-qty column. It has DateReceived, IsBackOrdered and DateAdded (NOT NULL, no default); dates are smalldatetime; Item and Qty are NOT NULL.
- **`tblLocation`** stores Zone/Aisle/Bay/Level/Bin as separate columns (unique together) plus LocationCode (15) and LocationCodeFormatted (20).
- **SSMA_TimeStamp** exists only on tblItems, tblLocation, tblProject, tblVendors, tblLabels, tblPdfDocuments and tblErrorLog. The busiest edit tables (ItemLocation, BOM, Order, OrderDetail) have **no concurrency column**.

App settings used: `MaintenanceMode`, `POFolder`, `MechanicalDrawingsFolder`, `QBImportFolder`, `HideAccess`, `FrontendPublishFolder`, `ItemLocationMax`.

---

## 2. Problems found in the source (fix during conversion)

**Bugs and gaps in behaviour**
1. **Column name mismatch (confirmed 2026-11-25):** only `tblOrderDetail.EstimatedAvalibilityDate` (misspelled) exists, so frmOrderDetailManager's reads/writes of `EstimatedAvailabilityDate` fail in Access today. The new app maps the real column.
2. **No way to create or pick an order:** frmOrderBuilder needs an active order (`SetActiveOrderId`), but nothing in the export calls it. The "Order Management" form is either missing from the export or was never built.
3. **Backorder lines lose their order:** a partial receipt creates a new `tblOrderDetail` row without `OrderId`.
4. **Item labels ignore the chosen label:** `Print_ItemLabel` always uses label ID 1 and a hard-coded printer (`ZDesigner ZD410-203dpi ZPL`). The form's label combo and `tblItems.DefaultLabel` have no effect.
5. **QB import never touches real data:** it writes to `dbo_tblItems_Test`, the type filter has a typo (`"Invetory Assembly"`), and the Excel round-trip isn't needed.
6. **Dead code in frmInventoryBinCount:** `UpdateItemLocationQty` references `Location`/`Qty` columns that don't exist. The live path goes through `modItemLocation`, so this is just clutter.
7. **Misleading name:** `LocationAssigned()` returns True when the location is **not** assigned.
8. **SQL injection risk:** most SQL is built by string concatenation. EF Core parameterises everything, which removes this whole class of bug.

**Schema issues**
| Issue | Fix (as a migration) |
|---|---|
| ~~No relationships~~ Corrected 2026-11-25: 6 FKs exist (see §1 findings). Still missing: OrderDetail→Item, InventoryCount→Item, Labels→LabelCategory, and indexes on FK columns | Add the missing FKs after orphan checks, and FK indexes, as small additive migrations in the phase that uses them |
| ItemLocation, BOM, Order, OrderDetail have no rowversion | Add `SSMA_TimeStamp` (rowversion, additive; Access handles it like the SSMA tables) in Phases 2–4 so concurrent edits are detected |
| `tblItemLocation.QtyAtLoc` is text | → `int` |
| `tblOrder.DateCreated/DateModified` and `tblVendors.DateAdded` are text | → `datetime2` |
| `tblOrder.VendorId` is text, but `tblVendors.ID` is int | Decide: FK to vendor ID, or keep the QB vendor name. Items use the QB vendor name today |
| `tblLabels.Category` is free text while `tblLabelCategory` exists | `CategoryId` FK |
| Labels have no printer; the printer is hard-coded | New `tblPrinters` table + nullable `tblLabels.PrinterId` FK (additive, Phase 1) — see §6 |
| `tblItems.User1`–`User4` + `Uset5` (typo) are non-QB **search codes** (UPC, QR, any other scannable code) | Phase 1: map them as `SearchCode1…5` and include them in every scan/lookup. Later (additive): an `tblItemCodes` child table (Item, CodeType, Code — unique) so an item can hold any number of codes; backfill from the User columns and drop them after cutover |
| Two location tables (`tblLoc` legacy, `tblLocation` live) | Retire `tblLoc` |
| Duplicate indexes (`tblItems` Item has both PK and IX; `tblLabelCategory` Id) | Drop the redundant ones |
| Active order stored per workstation in the registry | Keep per user/workstation, but in a `UserPreferences` table or local settings |
| No QuickBooks identity on items | Add nullable `QbListId` (unique, filtered) now, ready for the QB SDK sync later |

`SSMA_TimeStamp` (rowversion) columns are kept and mapped as EF concurrency tokens, so two workstations can't silently overwrite each other. SSMA only adds this column to some tables; the configurations map it only where `SchemaSnapshot.sql` shows it.

---

## 3. Target architecture

```
Durablast.Erp.sln
├─ Durablast.Erp.Domain       Entities, enums, value objects (LocationCode), constants, no EF dependency
├─ Durablast.Erp.Data         ErpDbContext, IEntityTypeConfiguration<T> per entity, Migrations, Repositories + UnitOfWork
├─ Durablast.Erp.Services     Business rules: ItemService, LocationService, BomService, OrderService,
│                             ReceivingService, InventoryCountService, LabelService (ZPL render),
│                             PrinterService (raw winspool), ScanWorkflowEngine, DocumentIndexService,
│                             QbImportService, ReportService, SettingsService, SoundService
├─ Durablast.Erp.Wpf          App host (Microsoft.Extensions.Hosting + DI), Views, ViewModels, styles, behaviours
└─ Durablast.Erp.Tests        xUnit: LocationCode parse/format, bulk generation, scan state machine,
                              receive/backorder split, ZPL token substitution, QB CSV mapping
```

**Packages** (versions centrally in `Directory.Packages.props`): CommunityToolkit.Mvvm, Microsoft.Extensions.Hosting, Microsoft.EntityFrameworkCore.SqlServer / .Design / .Tools, Serilog (file sink; `tblErrorLog` sink once its columns are verified), CsvHelper (Phase 6), ZXing.Net (barcodes in generated documents). No reporting tool for now; reports are generated documents (§6).

**Conventions** (same as the customer-manager solution): data annotations plus separate Fluent configuration classes, repository pattern, constructor DI, one ViewModel per view, `AsyncRelayCommand` for every DB call, and a short-lived `DbContext` per operation via `IDbContextFactory<ErpDbContext>`. Don't hold a context open for a whole screen.

**Configuration:** `appsettings.json` holds the connection string, the default (fallback) Zebra printer, sound folder and scanner prefix/suffix, with a per-workstation override file kept outside the ClickOnce install folder (`%LocalAppData%\DurablastERP\appsettings.workstation.json`). That replaces the workstation INI and modMSSQL link refresh. Shared settings stay in `tblAppSettings`.

---

## 4. EF Core migrations strategy (existing database)

The database already exists, so start with a **baseline migration**, not a fresh create:

1. **Scaffold once** into a scratch folder (`tools\Scaffold-Reference.ps1` → `scaffold-reference\`, not compiled, not committed). Use it as a reference only. Hand-write the clean entities and configurations, mapping to the existing names: `ToTable("tblItems")`, `HasColumnName("Uset5")`, and so on. The C# names can be clean while the DB names stay the same.
2. **Create `Baseline`** with `dotnet ef migrations add Baseline`. Keep the full `Up()` so a new dev/test database can be built from nothing.
3. **Prove there's no drift** by comparing schemas, not migrations: build a fresh LocalDB database from the migrations (`dotnet ef database update`), run `database\checks\SchemaSnapshot.sql` on it and on the live DB, and require identical results (columns, types, nullability, defaults, indexes, SSMA_TimeStamp). If they differ, fix the configuration, delete the Baseline and repeat. *(Corrected 2026-11-25: an empty `migrations add DriftCheck` only proves the model matches the last migration snapshot, not the live database.)*
4. **Mark the baseline as applied** on the existing database, once (test copy first, then production), with `database\scripts\MarkBaselineApplied.template.sql`. It creates `__EFMigrationsHistory` and inserts the Baseline row. Access is unaffected.
5. **Every later schema change** is a small, named migration. When a column changes type, use add-new → copy with `migrationBuilder.Sql("UPDATE … TRY_CONVERT…")` → verify → drop-old → rename. Write a pre-check query that lists rows that won't convert, and clean those first.
6. **Deployment:** don't auto-migrate on app start, because several workstations would race. Use `dotnet ef migrations script --idempotent` (review it, run it in SSMS) or `dotnet ef migrations bundle`. The app checks pending migrations at startup and refuses to run against an out-of-date schema, the same job the maintenance-mode check does today. The schema script always runs **before** the matching ClickOnce build is published (instructions doc §6).

**Running alongside Access (confirmed: same database, and Access stays in use during the build):** migrations must be **additive only**: new tables, nullable columns, indexes, FKs on clean data. Renames and type changes (`QtyAtLoc`, the text dates, `Uset5`, the `EstimatedAvalibilityDate` spelling) break Access linked tables, so they go into a **post-cutover** batch.

---

## 5. Screen design (form / subform, master–detail, scanner first)

**UI rules (from the user)**
- **No tabbed documents.** The app opens into the Item Scan & Lookup window; every other area opens as its own window from that window's menu bar or right-click menus, like Access forms. Several windows can be open side by side, and opening an area that's already open brings its window to the front instead of opening a duplicate.
- **Form + subform on one surface.** The master record is at the top or left, child records sit in an on-form grid below or right, and every field shows without clicking through pages.
- **Tabs only for optional detail**, such as an item's order history or BOM usage, or extra fields that are rarely filled in. They never hold the main workflow.

**Home window = Item Scan & Lookup (the app opens straight into it).** This replaces frmMainMenu, frmReports and frmItemManagement. Everything else is reached from this window's menu bar or its right-click menus, and opens in its own window.

*Layout, top to bottom:*
1. **Menu bar.**
   - **File:** Settings, QB Import…, Exit
   - **Inventory:** Warehouse Locations, Bin Count, Item Location Report
   - **Projects:** Project Manager / BOM
   - **Purchasing:** Orders, Receiving, Print Order Sheet
   - **Documents:** Purchase Orders, Mechanical Drawings
   - **Labels:** Label Editor, Print Text Label…
   - **Reports**
   - **Help:** About / version
2. **Scan bar.** A large scan/search box that always has focus after an action. Next to it:
   - Filters: Active only, Vendor ▾, Type ▾, Below Min, Clear filters
   - Print controls: label template ▾, Qty, **Print** (Ctrl+P)
   - **Auto-print on scan** checkbox, so a scan-and-print station can just scan, scan, scan
3. **Item grid (main area).**
   - Columns: Item · Description · MPN · Vendor · Type · QOH · Min · Max · On PO · Locations · Last Printed
   - Sort by clicking a header. Filters live as you type.
   - An exact scan match on Item, MPN or a search code (UPC/QR) selects that row, and prints it if Auto-print is on. Partial text filters the grid.
   - Active items are loaded once as a lightweight list and filtered in memory, so filtering is instant. Refresh (F5) reloads, and the list reloads automatically after a QB import.
4. **Detail panel (collapsible, below the grid).** A form for the selected item:
   - QB fields, read-only
   - **Search Codes** (UPC, QR, Code 3–5), editable
   - Default label, web link
   - **Locations subgrid**
5. **Status bar:** DB/server · version · printer · last action · maintenance-mode banner.

*Right-click menus (they act on the row or cell under the mouse):*
- **Item row:**
  - Print label, Print label as ▸ (templates), Print qty…
  - Set default label ▸
  - Assign location…, Bin count…
  - Add to order ▸ (open drafts / New order…), Show open order lines
  - Add to project BOM…, Show BOM usage
  - Open web link, Copy Item #, Copy MPN
  - Item location report
- **Vendor cell:**
  - Filter to this vendor
  - Items below Min for this vendor → Add to order…
  - Show open order lines for this vendor
  - Print vendor order sheet
- **Type or any other cell:** Filter by this value, Clear filters
- **Locations subgrid:** Edit qty, Move to…, Remove assignment, Print location label, Open in Warehouse

*Keyboard:* F2 or Esc focuses the scan box · Enter prints when Auto-print is on · Ctrl+P prints · Ctrl+L assigns a location · Ctrl+O adds to an order · F5 refreshes.

**Shared UI pieces**
- **Scan box control:** auto-focus, select-all on focus, Enter to submit, recognises command barcodes, gives sound and colour feedback (from modSounds and `HighlightScanInput`). *(Built in Phase 0: `Controls\ScanBox`.)*
- **ScanWorkflowEngine:** one state machine for Bin Count, Order Builder and BOM scanning. It handles the commands `QTY1…QTY1000`, `ADD/ASSIGN/+`, `RETURN/REMOVE/-`, `SAVE/ACCEPT/ENTER`, `CLEAR/RESET/CANCEL`. Each window only supplies its steps and its commit action. *(Built in Phase 0 with commit policies OnAccept and OnLastStep, sticky steps, and tests.)*
- **Item lookup:** a single `ItemLookupService` searches Item, MPN, Description and **SearchCode1–5** (UPC/QR, later `tblItemCodes`). An exact code match loads the item immediately; otherwise the matches appear in the results grid.
- **Transaction log subgrid** on scan windows: the last 20 actions, with **Undo** on the right-click menu.
- **Right-click menus** on data grids: right-click selects the row first; menu items bind to ViewModel commands (through a binding proxy) and grey out via `CanExecute`; multi-select is supported where it makes sense. The same commands get keyboard shortcuts.

| Window | Replaces | Layout (master → detail) | Right-click menu |
|---|---|---|---|
| **Warehouse** | frmWarehouseManagement, frmWarehouseBulkLabel, frmWarehouseLocationAssignment | **Left:** location grid, filterable by Zone/Aisle/Active. **Right, form:** location editor (code, active, comments, dates). **Subform:** items at this location. **Bulk Create** and **Assign Item** are small modal dialogs; Bulk Create previews the codes before saving. | *Locations (multi-select):* Print label(s), Activate/Deactivate, Assign item…, Edit comments, Delete (only if unassigned). *Items subform:* Edit qty, Remove, Open item |
| **Bin Count** | frmInventoryManagement, frmInventoryBinCount | Scan station form: large prompt, ITEM / LOCATION / QTY fields, pending qty. **Subform:** transaction log. Print-worksheet button. | *Log:* Undo, Open item, Open location |
| **Projects** | frmProjectManager, frmBomManager, frmBillOfMaterials | **Left:** project list (Open/Closed/All filter + search). **Right, form:** project header (ID, description, dates, specs, status). **Subform:** BOM grid (qty editable in the grid, extended cost, total footer). Collapsible scan strip above the BOM (mode/qty indicators). | *Projects:* Mark complete/Reopen, Print project sheet, Print BOM, Print label, Copy ID. *BOM:* +1 / −1, Set qty…, Set serial #…, Remove, Open item |
| **Orders** | frmOrderBuilder + the unfinished order-management attempt | See §5a | See §5a |
| **Receiving** | frmOrderDetailManager | **Top:** scan/search open lines. **Grid:** matching open lines (item, vendor, order #, ordered, ETA, backorder). **Form below:** receive panel (qty ordered, qty received, notes, ETA). A partial receipt splits off a backorder line that **keeps its OrderId**. | Receive all, Receive partial…, Set ETA, Mark backordered, Edit notes, Open order |
| **Documents** | frmDocumentConsole, frmPurchaseOrderConsole, frmMechanicalDrawingConsole, frmDocumentDatasheet, frmPdfLoader | One window class opened as either "Purchase Orders" or "Mechanical Drawings". Search box, document grid, optional preview pane on the right (WebView2). Rescan runs in the background with a progress bar. | Open, Open containing folder, Copy path, Remove from index, Rescan folder |
| **Labels** | frmLabelEditor | **Left:** template list grouped by category. **Right, form:** name, category, printer, active, ZPL editor; `{Tokens}` are detected automatically. Test print with sample values. | Duplicate, Activate/Deactivate, Test print, Delete |
| **Reports** | frmReports + 7 reports | Report list, parameter form, document preview, Print / Save as PDF | — |
| **Settings / QB Import** | tblAppSettings, INI, modInventory | Settings grid; QB import window (pick file → preview grid → apply) | Edit, Reset to default |

`frmStartup` (the "enable content" screen) and the publish/version/HideAccess code are dropped. Deployment is **ClickOnce published to a shared network folder** (decided 2026-11-25; settings and release order in the instructions doc §6).

### 5a. Order management (vendor-based ordering)

Goal: walk the shelves scanning items that need ordering, then print a sheet grouped by vendor so each vendor's order is easy to place.

**Orders window (master–detail, one surface)**
- **Left, master grid:** orders (Order #, Created, Status, line count, vendor count). Filter: Draft / Submitted / Received / All.
- **Right, header form:** Order #, Status, Created/Modified, notes. Buttons: **New Order**, **Submit**, **Print Order Sheet**, **Print Command Sheet**.
- **Right, lines subform** (sorted by Vendor, then Item): Vendor · Item · MPN · Description · Qty · QOH · Min/Max · Date Ordered · ETA. Qty is editable in the grid.
- **Scan strip above the lines** (shown only when the order is Draft): ITEM → QTYn… → SAVE / CLEAR, plus ADD/RETURN, using the shared engine. The order being scanned is simply the order selected in the window, so there is no hidden "active order" in the registry.
- **Optional helper button:** "Add items below Min" pre-fills lines where QOH < Min, with suggested qty Max − QOH. You can review and edit them before saving.

**Workflow**
1. **Draft:** scan items in (mixed vendors is fine). Scanning an item that's already on the order adds to its line.
2. **Print Order Sheet:** grouped by vendor (each vendor's preferred-vendor name from QB as a header), with MPN, qty and item barcode, ready for calling or emailing each vendor. This replaces `rptOrderReport` / `qryInventoryOrderList`.
3. **Submit:** stamps `DateOrdered` on the lines and sets status to Submitted. You can submit one vendor group at a time (right-click the vendor header → Mark vendor ordered).
4. **Receiving:** lines are received in the Receiving window. When every line is received, the order flips to Received.

**Right-click menus:** *Orders:* Open, Submit, Print order sheet, Duplicate as new draft, Close/Cancel. *Lines:* Edit qty, Edit notes, Set ETA, Mark backordered, Mark vendor ordered, Receive…, Delete line, Open item.

**Data:** `tblOrder` and `tblOrderDetail` stay as they are (additive only while Access runs). Vendor comes from `tblItems.Vendor` (the QB preferred vendor name), so `tblOrder.VendorId` stays optional. Additive migration: FK `tblOrderDetail.OrderId → tblOrder.ID` (after an orphan check) and an index on `(OrderId, Item)`.

## 6. Printing and reports

- **ZPL labels:** `LabelService.Render(template, IDictionary<string,string>)` fills in the template, and `PrinterService.SendRaw(zpl, printer)` sends it (port of modPrinter's winspool calls). Print resolves the item's `DefaultLabel`, then the template selected in the UI, then the category default. The 20-label cap stays as a confirmation prompt. *(Phase 0 built `PrinterService`, `PrinterResolver` and `ZplTemplate.Render`, which strips `^`/`~` from values and leaves unknown tokens visible.)*
- **Printer per label template (decided 2026-11-25):** each template names a **logical printer**, not a Windows driver name. Today the Zebras are installed locally on each PC; they're moving to a print server soon, and this design covers both without changing any templates.
  - **New table `tblPrinters`** (additive): `Id`, `Name` (e.g. "Shop Zebra", "Receiving Zebra"), `SharePath` (nullable; filled in once the print server exists, e.g. `\\PRINTSRV\Zebra-Receiving`), `Active`, `Notes`.
  - **`tblLabels.PrinterId`**: a nullable FK to `tblPrinters` (additive, so Access is unaffected).
  - **Workstation printer map** in the per-workstation settings file maps a logical name to that PC's local printer, e.g. `"Shop Zebra": "ZDesigner ZD410-203dpi ZPL"`. This is what's used **now**, while printers are local.
  - **Resolution order at print time:** workstation map → `tblPrinters.SharePath` → the workstation's default printer. If none of these resolves, the status bar names the template and the logical printer that couldn't be found. Nothing is sent to another printer silently.
  - **Moving to the print server:** fill in `SharePath` for each printer in Settings → Printers, then clear the workstation map entries. No template edits and no new release are needed.
  - **UI:** the label editor gets a **Printer ▾** listing `tblPrinters` plus "(workstation default)", and test print uses it. Settings gets a small **Printers** grid (name, share path, active). On each PC, Settings shows the workstation map, with a dropdown of that PC's installed printers for each logical printer.
- **Reports (decided 2026-11-25): generated documents first, a reporting tool later.** Each report is a printable document built in code by its own generator class behind `IReportService` (e.g. `VendorOrderSheetDocument`, `BinCountWorksheetDocument`). It opens in a preview window with **Print** and **Save as PDF**. No report designer is bought or installed for now.
  - Default approach: WPF's built-in `FlowDocument` / `DocumentViewer` for layout, preview and printing (no extra package), with PDF through "Microsoft Print to PDF". A code-based PDF library can sit behind the same interface later if direct PDF output is needed.
  - Barcodes (command and item barcodes) are rendered as images with ZXing.Net.
  - Shared building blocks (page header with company/title/date, page x of y, data table, barcode cell, vendor group header) keep each new report mostly data mapping.
  - Because callers only see `IReportService`, a designer-based tool can replace individual reports later without changing the windows that print them (see Backlog).

  Reports to build: Bin Count and Order Command worksheets (command barcodes), Project Sheet, Project BOM, Item Location Inventory, and the vendor-grouped Order Sheet.

---

## 7. QuickBooks import

Read the QB CSV export directly with CsvHelper (no Excel conversion). Map it to a typed `QbItemRow` and filter by type (Inventory Part, Non-inventory Part, Group, Inventory Assembly). Show a **preview/diff grid** (new / changed / unchanged / missing from QB), then upsert into `tblItems` in one transaction. Log the run (`QbImportLog` table: file, counts, user). The import goes behind an `IQuickBooksItemSource` interface, so the QB SDK/Desktop connector can replace the CSV reader later without touching the sync logic. That's also why `QbListId` is added in §2.

---

## 8. Phased delivery

| Phase | Scope | Done when |
|---|---|---|
| 0. Foundation | Solution, DI host, Serilog, settings, `ErpDbContext` + all entity configurations, **Baseline migration applied with a clean schema comparison**, PrinterService, SoundService, ScanBox control, ScanWorkflowEngine + tests, **ClickOnce publish profile to the network share** | App launches, connects, shows the shell; a ZPL test print works; a test workstation installs and auto-updates from the share |
| 1. Home window & Labels | Item Scan & Lookup home window (grid, scan bar, menu bar, right-click menus, detail panel), label editor (with printer per template), label printing, Printers settings + workstation printer map, `UserPreferences` (window size/position and other remembered choices), maintenance-mode kick-out timer; migration `AddPrintersAndLabelPrinter` | Replaces "Scan & Print Item Labels" day to day |
| 2. Warehouse & Bin Count | Locations, bulk create, assignment, bin count, location labels | Warehouse staff switch over |
| 3. Projects & BOM | Combined screen, scanning, project/BOM reports | |
| 4. Orders & Receiving | Orders window (§5a), vendor-grouped order sheet, receiving; FK + OrderId fix | Order is scanned, printed by vendor and received end-to-end |
| 5. Documents | Indexer + viewer | |
| 6. QB import | CSV import with preview; `QbListId` | First real import into `tblItems` |
| 7. Cutover & cleanup | Retire Access; post-cutover migrations (type fixes, renames, `tblLoc` drop, FKs) | Access front end archived |

Phases 1–5 can run alongside the Access front end because their migrations are additive only.

**Current phase: 0 (Foundation). Code side complete 2026-11-30; on-site verification remaining.**
Visual Studio solution `Durablast.Erp.sln` built (5 projects, about 70 unit test cases, not yet compiled on a Windows machine). Done in code: DI host, Serilog file logging, workstation settings, startup gate (connection / pending migrations / maintenance mode), all 15 entity configurations, PrinterService + PrinterResolver, SoundService + sounds, ScanBox, ScanWorkflowEngine, home window shell, ClickOnce profile, schema-check and baseline scripts. Code is on GitHub: `joedavis01/SafeHavenErp` (`main`), cloned to `C:\Claude\ERP_WPF` on each dev PC. The tblErrorLog Serilog sink was added 2026-11-30 (background writer, skips EF/SqlClient events, `ErrorLog:WriteToDatabase` switch, Help → Write test error to log). Done on site: solution builds (one missing `using` fixed; System.Security.Cryptography.Xml pinned to 9.0.15 for GHSA-w3x6-4m5h-cxqf) · scaffold of `DBErp` taken and all 15 configurations rewritten from it (columns, types, defaults, indexes, the 6 FKs; EF's automatic FK indexes switched off so the Baseline matches). Still to do, all in `docs\Phase0-Checklist.md`: run the tests · create the Baseline and prove it with the `SchemaSnapshot.sql` comparison · mark it applied (test copy, then production) · test print on a Zebra · ClickOnce install and auto-update on a test workstation · tblErrorLog sink.

---

## 9. Decisions and open questions

**Decided (2026-11-25)**
- Same SQL Server database as the Access front end, and Access stays in use during the build → additive-only migrations until cutover.
- The order system's purpose: scan items into an order and print it grouped by vendor (§5a).
- User1–User4/Uset5 are non-QB search codes (UPC, QR, other scannable codes), used in every lookup.
- Home window is the Item Scan & Lookup grid with a menu bar and right-click menus; other areas are separate windows with form/subform master–detail layouts; no tabbed documents; tabs only for optional detail.
- **Deployment: ClickOnce published to a shared network folder** (UNC path), update check before start, minimum required version = current. Procedure in the instructions doc §6.
- Project rules and UX effort budgets live in `Durablast-ERP-Project-Instructions.md` / `CLAUDE.md`.
- **Label templates name the printer**, as a logical printer (`tblPrinters` / `tblLabels.PrinterId`). Printers are local on each PC for now, mapped per workstation, and are moving to a print server soon (`SharePath`). The workstation default is the fallback (§6).
- **Reports are generated documents** (built in code behind `IReportService`); a reporting tool is added later (§6, Backlog).
- **No purchased code-signing certificate.** ClickOnce manifests are signed with a free **self-signed certificate** that the workstations are set to trust (setup in the instructions doc §6; scripts in `tools\`).
- **Drift check = schema snapshot comparison** (live DB vs a DB built from the migrations), not an empty `DriftCheck` migration (§4).
- **Phase 0 deliberately defers** window-position memory and the maintenance kick-out timer (Phase 1), and repositories (added with the first real query in Phase 1).
- **Source control: GitHub `joedavis01/SafeHavenErp`** (decided 2026-11-30); each dev PC clones it to `C:\Claude\ERP_WPF`. Claude pushes through the Claude GitHub App.
- Central NuGet package management (`Directory.Packages.props`) with transitive pinning for security fixes; Services targets `net10.0-windows` because raw printing uses winspool.
- **The Baseline maps only the 15 tables the app uses**, column-for-column from the scaffold, including the existing FKs and indexes (with SSMA's constraint names). Access-only, legacy and staging tables stay out. EF's automatic FK-index convention is off; FK indexes come later as deliberate migrations.
- ETA column (former open question 5): only the misspelled `EstimatedAvalibilityDate` exists; mapped as is.

**Still open**
1. Keep the `tbl*` table names permanently (clean C# names via mapping)? The recommendation is yes.
2. Should `tblItemCodes` (unlimited codes per item) come in Phase 1, or should Phase 1 stay on the five User columns?
3. UNC path for the ClickOnce share. Are the workstations on a Windows domain? (If so, Group Policy can push the signing certificate to them.)
4. Production is `DBErp` on `planbserver\sqlexpress`. Is there a **test copy** yet, or does one need to be restored (needed before marking the Baseline applied)?
5. What does `tblItems.DefaultLabel` hold today: a label ID as text, or a label name? (Phase 1, label printing.)
6. How is `tblItems.ShelfCount` maintained today, and should Bin Count update it? It's the allocation quantity, separate from QB's QOH. (Phase 2.)
7. Bin counts aren't tied to a location (`tblInventoryCount` has no location column). Is a per-location count history needed? That would be an additive column. (Phase 2.)

---

## 10. Backlog (ideas parked until their phase)

- **Reporting tool with a visual designer** (after the generated documents are in use, or post-cutover). Candidates noted 2026-11-25: DevExpress Reports (paid, designer inside VS 2026), Telerik Reporting (paid, .NET designer was in preview), FastReport Open Source (free, separate designer), RDLC (free, community viewer port, WinForms viewer hosted in WPF). Swap in report by report behind `IReportService`.
- **Publicly trusted signing** if the app ever has to install on PCs that the self-signed certificate can't be pushed to: Azure Artifact Signing (formerly Trusted Signing), Basic plan about USD 9.99/month as of 2026-11. Re-signing with a new certificate may require one reinstall per workstation.
- **Order scanning commit style (Phase 4):** the engine supports commit on ACCEPT and commit on last step. "Scan item (+ QTYn)" for orders may need a third style (QTYn after the item adjusts the line just added). Decide during the Phase 4 workflow review.
