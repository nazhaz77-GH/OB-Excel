-- Add FX rate table and FxRate/NetValue$ columns to OB_Excel and OB_ExcelDuplicates

-- FX rates table: 1 foreign unit = X USD (e.g. EUR -> 1.085)
CREATE TABLE [ob].[OB_FxRates] (
    [Currency]   NVARCHAR(10)  NOT NULL,
    [RateToUSD]  DECIMAL(18,6) NOT NULL,
    [UpdatedAt]  DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedBy]  NVARCHAR(100) NULL,
    CONSTRAINT PK_OB_FxRates PRIMARY KEY ([Currency])
);

-- Seed USD (always 1:1)
INSERT INTO [ob].[OB_FxRates] ([Currency], [RateToUSD]) VALUES ('USD', 1.000000);

-- Add FxRate and NetValue$ to main table
ALTER TABLE [ob].[OB_Excel] ADD [FxRate]    DECIMAL(18,6) NULL;
ALTER TABLE [ob].[OB_Excel] ADD [NetValue$] DECIMAL(18,2) NULL;

-- Keep duplicates table in sync
ALTER TABLE [ob].[OB_ExcelDuplicates] ADD [FxRate]    DECIMAL(18,6) NULL;
ALTER TABLE [ob].[OB_ExcelDuplicates] ADD [NetValue$] DECIMAL(18,2) NULL;
