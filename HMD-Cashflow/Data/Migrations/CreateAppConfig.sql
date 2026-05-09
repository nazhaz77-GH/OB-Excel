-- Creates ob.OB_AppConfig table and seeds a single default row.
-- Run once against hmd-finance-db.

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'ob')
    EXEC('CREATE SCHEMA ob');

IF OBJECT_ID('ob.OB_AppConfig', 'U') IS NULL
CREATE TABLE [ob].[OB_AppConfig] (
    [Id]                  INT IDENTITY(1,1) PRIMARY KEY,
    [FileSource]          NVARCHAR(20)  NOT NULL DEFAULT 'Local',
    [LocalFilePath]       NVARCHAR(500) NULL,
    [SharePointSiteUrl]   NVARCHAR(500) NULL,
    [SharePointFilePath]  NVARCHAR(500) NULL,
    [TenantId]            NVARCHAR(100) NULL,
    [ClientId]            NVARCHAR(100) NULL,
    [ClientSecret]        NVARCHAR(200) NULL,
    [UpdatedAt]           DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

-- Seed a single default row if empty
IF NOT EXISTS (SELECT 1 FROM ob.OB_AppConfig)
    INSERT INTO ob.OB_AppConfig (FileSource) VALUES ('Local');
