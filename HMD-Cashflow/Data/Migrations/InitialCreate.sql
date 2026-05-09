-- Run once to create config tables.
-- EF Core migrations are intentionally avoided to keep Azure deployment simple.

IF OBJECT_ID('dbo.hmd_cashflow_AppConfig', 'U') IS NULL
CREATE TABLE dbo.hmd_cashflow_AppConfig (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    FileSource      NVARCHAR(20)  NOT NULL DEFAULT 'Local',
    LocalFilePath   NVARCHAR(500) NULL,
    SharePointSiteUrl  NVARCHAR(500) NULL,
    SharePointFilePath NVARCHAR(500) NULL,
    TenantId        NVARCHAR(100) NULL,
    ClientId        NVARCHAR(100) NULL,
    ClientSecret    NVARCHAR(200) NULL,
    TargetTable     NVARCHAR(200) NULL,
    UpdatedAt       DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

IF OBJECT_ID('dbo.hmd_cashflow_FilterConfig', 'U') IS NULL
CREATE TABLE dbo.hmd_cashflow_FilterConfig (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    Name                NVARCHAR(100) NOT NULL DEFAULT 'Default',
    SelectedColumnsJson NVARCHAR(MAX) NOT NULL DEFAULT '[]',
    RowConditionsJson   NVARCHAR(MAX) NOT NULL DEFAULT '[]',
    UpdatedAt           DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

-- Seed a single default row for each config if empty
IF NOT EXISTS (SELECT 1 FROM dbo.hmd_cashflow_AppConfig)
    INSERT INTO dbo.hmd_cashflow_AppConfig DEFAULT VALUES;

IF NOT EXISTS (SELECT 1 FROM dbo.hmd_cashflow_FilterConfig)
    INSERT INTO dbo.hmd_cashflow_FilterConfig (Name) VALUES ('Default');
