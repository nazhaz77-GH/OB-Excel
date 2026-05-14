-- Drop FxRate and NetValue$ columns from ob.OB_Excel and ob.OB_ExcelDuplicates.
-- These values are now derived on-the-fly by ob.vw_OB_Excel (see CreateView_OB_Excel.sql).
-- Power BI and other consumers should query the view instead of the table.

IF COL_LENGTH('ob.OB_Excel', 'FxRate') IS NOT NULL
    ALTER TABLE [ob].[OB_Excel] DROP COLUMN [FxRate];

IF COL_LENGTH('ob.OB_Excel', 'NetValue$') IS NOT NULL
    ALTER TABLE [ob].[OB_Excel] DROP COLUMN [NetValue$];

IF COL_LENGTH('ob.OB_ExcelDuplicates', 'FxRate') IS NOT NULL
    ALTER TABLE [ob].[OB_ExcelDuplicates] DROP COLUMN [FxRate];

IF COL_LENGTH('ob.OB_ExcelDuplicates', 'NetValue$') IS NOT NULL
    ALTER TABLE [ob].[OB_ExcelDuplicates] DROP COLUMN [NetValue$];
