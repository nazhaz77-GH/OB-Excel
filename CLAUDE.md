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
- Primary key: Seeker
- All other columns used for joins (e.g. Sold-To Party, PGI Date) are regular columns, no PK/unique constraint needed

## Field Mapping Validation Rules
- Exact match → green, auto-accepted
- Slight mismatch (same after stripping punctuation and spaces) → amber, user must click Accept → mapping saved with corrected name, load proceeds
- Column completely missing from Excel → red, user must click Accept → load proceeds with NULL for that column
- Seeker missing → red, no Accept option, load is blocked entirely

## Field Mapping Page
- UI page showing fixed 114 SQL column names mapped to Excel header names
- User can correct mismatches in the UI and save the mapping to the database
- Mapping persists to database, shared across all users
- On load, app validates Excel headers against saved mapping and reports mismatches clearly
- Validate button checks against a local Excel file path

## Database
- Server: hmd-finance-sqlsvr.database.windows.net
- Database: hmd-finance-db
- Schema: ob (all tables in this project use ob. prefix)
- Tables: ob.OB_Excel (114 cols, PK Seeker), ob.OB_FieldMapping (field mapping config), ob.OB_AppConfig, ob.OB_ExcelDuplicates
- **IMPORTANT**: ob.OB_ExcelDuplicates mirrors all 114 columns of ob.OB_Excel (plus DupId, RunId, RowNum). If the column structure of ob.OB_Excel ever changes, ob.OB_ExcelDuplicates must be updated in sync. Update both: the SQL migration and the GetColumnList() method in SqlBulkCopyService.cs.

## Key Technical Decisions
- SqlBulkCopy for SQL Server load (truncate + full reload daily)
- Publish framework-dependent, no -r RID flag (fixes Azure deployment issue)
- SignalR for live log streaming to UI
- File source: Local (now) and SharePoint via Microsoft Graph API (later)
- SharePoint: https://mobileintra.sharepoint.com/teams, constant path, new file daily
