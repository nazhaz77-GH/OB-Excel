-- Add last-upload tracking columns to ob.OB_AppConfig
-- Captures the name and time of the last successfully uploaded orderbook file,
-- so it can be displayed in the UI and consumed via the public status API.

IF COL_LENGTH('ob.OB_AppConfig', 'LastUploadedFileName') IS NULL
    ALTER TABLE [ob].[OB_AppConfig] ADD [LastUploadedFileName] NVARCHAR(255) NULL;

IF COL_LENGTH('ob.OB_AppConfig', 'LastUploadedAt') IS NULL
    ALTER TABLE [ob].[OB_AppConfig] ADD [LastUploadedAt] DATETIME2 NULL;

IF COL_LENGTH('ob.OB_AppConfig', 'LastUploadedBy') IS NULL
    ALTER TABLE [ob].[OB_AppConfig] ADD [LastUploadedBy] NVARCHAR(200) NULL;
