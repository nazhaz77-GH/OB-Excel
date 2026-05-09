-- Removes SharePoint credential columns from ob.OB_AppConfig.
-- Credentials are now stored in App Service Configuration / appsettings.
-- Run once against hmd-finance-db.

IF COL_LENGTH('ob.OB_AppConfig', 'TenantId')    IS NOT NULL ALTER TABLE ob.OB_AppConfig DROP COLUMN TenantId;
IF COL_LENGTH('ob.OB_AppConfig', 'ClientId')    IS NOT NULL ALTER TABLE ob.OB_AppConfig DROP COLUMN ClientId;
IF COL_LENGTH('ob.OB_AppConfig', 'ClientSecret') IS NOT NULL ALTER TABLE ob.OB_AppConfig DROP COLUMN ClientSecret;
