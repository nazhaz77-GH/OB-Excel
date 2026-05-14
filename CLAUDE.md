# HMD-Cashflow

## Rules
- Never assume. Never execute without explicit confirmation.
- Always present a plan and wait for approval before writing, deleting, or running anything.

## Data Structure
- Source: Excel orderbook file, 114 columns, ~40k rows
- Columns matched by header name, never by position
- Two duplicate header pairs resolved by occurrence order:
  - 1st "Delivered Quantity" → HMD to Customer | 2nd → ODM Delivered Quantity
  - 1st "Invoiced Quantity"  → HMD to Customer | 2nd → ODM Invoiced Quantity
- Date columns stored as Excel serial numbers → convert to proper DATE in SQL
- Primary key: (Seeker, Material Code, Ext. Delivery ID, Outbound Delivery) — composite PK
- All 4 PK columns are NOT NULL in the database
- All other columns used for joins (e.g. Sold-To Party, PGI Date) are regular columns, no PK/unique constraint needed

## Field Mapping Validation Rules
- Exact match → green, auto-accepted
- Slight mismatch (same after stripping punctuation and spaces) → amber, user must click Accept → mapping saved with corrected name, load proceeds
- Column completely missing from Excel → red, user must click Accept → load proceeds with NULL for that column
- **All 4 PK columns are Required**: Seeker, Material Code, Ext. Delivery ID, Outbound Delivery. If ANY of them is missing from Excel, the load is blocked entirely. The block banner lists all missing required columns by name (not just Seeker).
- Required flag is system-controlled via ob.OB_FieldMapping.IsRequired and must NOT be editable from the UI.

## Field Mapping Page
- UI page showing fixed 114 SQL column names mapped to Excel header names
- User can correct mismatches in the UI and save the mapping to the database
- Mapping persists to database, shared across all users
- On load, app validates Excel headers against saved mapping and reports mismatches clearly
- Validate button works for both Local and SharePoint sources (downloads SharePoint file to validate headers)
- **Save Mappings only updates ExcelColumnName** — never overwrites IsRequired / SqlColumnName / OccurrenceIndex (those are system-controlled, fetched from DB and preserved). This prevents bool model-binding quirks from wiping the IsRequired flag.

## Database
- Server: hmd-finance-sqlsvr.database.windows.net
- Database: hmd-finance-db
- Schema: ob (all tables in this project use ob. prefix)
- Tables: ob.OB_Excel (114 cols, composite PK), ob.OB_FieldMapping, ob.OB_AppConfig, ob.OB_ExcelDuplicates, ob.OB_FxRates, ob.OB_ScheduleSlot, ob.OB_EtlRunLog
- Views: **ob.vw_OB_Excel** — derived columns (FxRate, NetValue$, IsBacklog, …) live here. Power BI and other consumers must query this view, NOT ob.OB_Excel directly.
- **IMPORTANT**: ob.OB_ExcelDuplicates mirrors all columns of ob.OB_Excel (plus DupId, RunId, RowNum). If ob.OB_Excel columns ever change, update ob.OB_ExcelDuplicates in sync. Update both: the SQL migration and GetColumnList() in SqlBulkCopyService.cs.

### ob.OB_AppConfig (single-row settings table)
Columns:
- FileSource (`Local` | `SharePoint`)
- LocalFilePath, SharePointSiteUrl, SharePointFilePath
- UpdatedAt
- **Upload/load tracking** (set after each successful ETL run, regardless of source):
    - LastUploadedFileName — original filename for Local, resolved filename for SharePoint wildcard
    - LastUploadedAt — UTC timestamp of last successful ETL completion
    - LastUploadedBy — UPN of user who triggered (NULL for scheduled runs / no SSO)
- **Scheduling**:
    - ScheduleEnabled BIT — master switch for the background scheduler

Migrations that built this table over time:
- CreateAppConfig.sql (initial)
- AlterAppConfig_RemoveCredentials.sql (removed inline secrets)
- AlterAppConfig_AddUploadTracking.sql (LastUploaded* columns)
- AlterAppConfig_AddScheduleEnabled.sql (master switch)

## Derivations Pattern — ob.vw_OB_Excel
- All derived/computed columns live in the view, not in the underlying table.
- Why: one source of truth for business rules; values always reflect current state; no re-ETL needed when rules change; ob.OB_Excel stays as "raw orderbook as loaded from SAP".
- Power BI and any downstream queries should read `ob.vw_OB_Excel`, not the table.
- To add a new derivation: edit the view definition in Data/Migrations/CreateView_OB_Excel.sql, then re-run the migration. No code change needed.

### Derived columns currently in the view
- **FxRate** — joined from ob.OB_FxRates by `Transactional Currency for Net Value`
- **NetValue$** — `ROUND([Net Value] * FxRate, 2)`. NULL if no FxRate for the currency.
- **IsBacklog** — `'Backlog'` when: PGI Date < today − 2 days AND no Allocation Block AND no Rejection Reason AND Invoiced Quantity = 0 (or NULL). Otherwise NULL.

## FX Rate Configuration (ob.OB_FxRates)
- Columns: Currency (PK), RateToUSD DECIMAL(18,6), UpdatedAt, UpdatedBy
- Rate convention: 1 foreign unit = X USD (e.g. EUR → 1.085). NetValue$ = Net Value × FxRate (computed in the view).
- USD is always seeded as 1.0 and is locked (cannot be edited in UI)
- FX Rates page (/FxRates): manage rates, refresh from open.er-api.com API (free, no key), save to DB
- Priority currencies shown at top of FX Rates page: USD, EUR, GBP, CNY, INR, AED, EGP
- Missing currencies (no saved rate) → FxRate and NetValue$ are NULL for those rows in the view
- Migration: Data/Migrations/AddFxRates.sql creates ob.OB_FxRates (still required for the view to function)

## Key Technical Decisions
- SqlBulkCopy for SQL Server load (truncate + full reload on each run)
- Publish framework-dependent, no -r RID flag (fixes Azure deployment issue)
- SignalR for live log streaming — broadcasts to ALL clients (Clients.All) so scheduled runs are visible to anyone watching /Run
- File source: both Local and SharePoint via Microsoft Graph API — both working
- SharePoint site: https://mobileintra.sharepoint.com/teams/ordermanagement
- SharePoint file path supports wildcards (`*`) for auto-pick-latest. Recommended: `/Reports/Global OB/CloudERP Global OB/S4HANA Global OB *.xlsb`
- Derived columns live in `ob.vw_OB_Excel` view, never in the table (one source of truth, no ETL re-run when rules change)
- ETL pipeline is concurrency-locked via singleton EtlStatusService (SemaphoreSlim 1,1) — manual and scheduled runs can never overlap
- Every ETL run is recorded in ob.OB_EtlRunLog (StartedAt, EndedAt, TriggerType, TriggeredBy, Status, RowsLoaded, DuplicateRows, DurationSeconds, ResolvedFileName, ErrorMessage)
- web.config in project root sets maxAllowedContentLength=209715200 (200MB) for Azure IIS upload limit
- All timestamps are UTC throughout (DB, API, schedule slots, log entries)

## Azure Deployment
- App Service Plan: hmd-cashflow-win-plan (Basic B1, North Europe)
- Web App: hmd-orderbook-win.azurewebsites.net
- Connection string: DefaultConnection (SQLAzure) — same DB as cashflow app
- App settings: AzureAd__TenantId, AzureAd__ClientId, AzureAd__ClientSecret
- Managed identity assigned to hmd-orderbook-win (principalId: 6013d477-2b65-4405-af46-604ca05f43a3)
- Deploy command: az webapp deploy --resource-group FinanceAI --name hmd-orderbook-win --src-path "c:/dev/OB_Integration/HMD-Cashflow/publish.zip" --type zip
- Publish: dotnet publish -c Release -o publish then Compress-Archive publish\* publish.zip

## SharePoint Integration Status — WORKING
- GraphApiService.cs is fully implemented using Microsoft.Graph SDK v5
- App Registration: HMD-Cashflow (ClientId: 0755c4e6-220f-4a85-b51f-8dcbfcbb540e)
- Permissions granted (admin-consented): Sites.Read.All + Sites.ReadWrite.All
- Tenant-level app-only auth: enabled by IT (Set-SPOTenant -DisableCustomAppAuthentication $false)
- Graph API site key format: mobileintra.sharepoint.com:/teams/ordermanagement
- Site ID: mobileintra.sharepoint.com,4a824bf0-2c3a-494f-b399-622d199add87,3b36e996-f902-45ed-965a-13892d425a3f
- File path format: must NOT include `/Shared Documents/` prefix. The Graph API drive is already the default document library; path starts with the first folder after Documents. Correct: `/Reports/Global OB/CloudERP Global OB/...`

### SharePoint wildcard support
- File path supports `*` to auto-pick the most recently modified file each ETL run.
- Recommended config: `/Reports/Global OB/CloudERP Global OB/S4HANA Global OB *.xlsb`
- GraphApiService.ResolveDriveItemAsync handles both exact and wildcard modes.

## API Endpoints (for downstream consumers)
- **GET /api/orderbook/status** — JSON status feed, no authentication. Returns:
    ```json
    {
      "fileName":            "S4HANA Global OB 20260514-AM.xlsb",
      "uploadedAt":          "2026-05-14T08:00:11Z",
      "uploadedBy":          "nazeerul.hazard@hmdglobal.com or null",
      "fileSource":          "Local | SharePoint",
      "sharePointSiteUrl":   "... (only when fileSource = SharePoint)",
      "sharePointFilePath":  "... (only when fileSource = SharePoint)"
    }
    ```
    Implemented in `Pages/Api/OrderBookStatus.cshtml.cs`. Reads from ob.OB_AppConfig.
- **POST /api/etl/run** — internal trigger from /Run page. Body: `{ connectionId }`. Returns 200 OK and fires the ETL asynchronously.
- **/api/etlduplicates** — duplicate review APIs (Data, Resolve, Download).
- **/api/etl/...** — see Pages/Api/ folder for the full set.

## Run Page (/Run) — Live ETL Surface
- Source banner — "Source: [Local|SharePoint]   Next ETL will read: <filename>   Uploaded: ... by ..."
- Status badge (top of card) — Idle / Running (Manual or Scheduled, since HH:mm UTC) / Failed
- Live SignalR log — broadcasts to ALL connected /Run browsers, so scheduled runs are visible regardless of who's watching
- Status badge polls `/Run?handler=Status` on page load + refreshes on every ETL event (via a `__ETL_STATUS_CHANGED__` SignalR marker that is filtered from the visible log)
- Recent Runs panel — table of last 10 entries from ob.OB_EtlRunLog (StartedAt, TriggerType, TriggeredBy, Status, RowsLoaded, DuplicateRows, DurationSeconds, ResolvedFileName, ErrorMessage). Failed rows show the error inline.
- Duplicate review panel — appears only when a run held back duplicate-PK rows; offers Confirm/Discard per row + Excel download.

## File Source Page (/FileSource)
- Source toggle: Local upload or SharePoint
- Local upload uses XHR with a live percentage progress bar (Save button intercepted only when a file is present; without a file the form submits instantly)
- SharePoint section includes a collapsible "How do I fill these fields?" guide with examples (no /Shared Documents/ prefix, wildcard `*` support, Test Connection format)
- Test Connection button confirms site + drive + file resolution; reports the resolved filename when a wildcard is used
- LastUploaded info shown in a green panel at the top of the page after any successful upload

## Schedule Page (/Schedule)
- Configure up to 5 daily UTC time slots
- Master switch (Scheduling ON/OFF) at top — pauses ALL slots without losing slot config
- When OFF, a yellow banner explicitly states "Scheduling is currently OFF"
- Per-slot: time picker (UTC), optional label, enabled checkbox, last run timestamp
- Blank time fields are treated as "unused" and deleted on save; up to 5 enforced in app layer
- **Form binding gotcha** (fixed): for both the master switch and per-slot Enabled checkboxes, the hidden `value="false"` input MUST come AFTER the checkbox so the bool model binder takes "true" first when checked

## Scheduler — Auto-run ETL
- Background hosted service `ScheduledEtlService` ticks every 30 seconds.
- Master switch: `ob.OB_AppConfig.ScheduleEnabled` (default true). UI toggle at top of /Schedule.
- Per-slot config: `ob.OB_ScheduleSlot` (up to 5 daily UTC time slots, app enforces the max). Each slot has TimeUtc, IsEnabled, LastRunAt.
- Each slot fires at most once per UTC day. App restart catches up missed slots for the current day if the slot time has passed and the slot hasn't run yet.
- All run history is recorded in `ob.OB_EtlRunLog` (StartedAt, EndedAt, TriggerType, Status, RowsLoaded, DurationSeconds, ResolvedFileName, ErrorMessage).
- Concurrency lock: `EtlStatusService` singleton with SemaphoreSlim prevents overlapping runs.
- SignalR log broadcasts to all connected /Run browsers — manual and scheduled runs both visible live.
- /Run page status badge polls /Run?handler=Status on load and updates on every ETL event.
- Recent Runs panel on /Run shows the last 10 runs with full details.
- Required: Always On must be enabled in Azure App Service (Basic B1+) or scheduled runs won't fire when app sleeps.

## Pending Tasks
- [ ] Run these migrations on hmd-finance-db (in order):
    - Data/Migrations/CreateScheduleSlots.sql
    - Data/Migrations/CreateEtlRunLog.sql
    - Data/Migrations/AlterAppConfig_AddScheduleEnabled.sql
    - Data/Migrations/AlterAppConfig_AddUploadTracking.sql (if not already run)
    - Data/Migrations/AlterOB_Excel_DropFxColumns.sql
    - Data/Migrations/CreateView_OB_Excel.sql
- [ ] Push current code to Git
- [ ] Deploy updated publish.zip to hmd-orderbook-win
- [ ] Enable Always On in Azure App Service so scheduler keeps running 24/7
- [ ] Add managed identity (hmd-orderbook-win) as DB user in hmd-finance-db
- [ ] Azure SSO via HMD-Cashflow App Registration (pending IT setup)
- [ ] Index page redirect: / → /FileSource
- [ ] Point Power BI at ob.vw_OB_Excel (not ob.OB_Excel) once reports are built
