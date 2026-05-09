-- Widens short NVARCHAR columns in ob.OB_Excel that may be too narrow for real data.
-- Safe to run multiple times (ALTER COLUMN to a wider type is always safe).
-- Run once against hmd-finance-db.

ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Country Code of Sold-To]              NVARCHAR(100) NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Country Code of Ship-to]              NVARCHAR(100) NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Country of Origin]                    NVARCHAR(100) NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Final Destination Country]            NVARCHAR(100) NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Transactional Currency for Net Value] NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Sales Order Type]                     NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Sales Order Item]                     NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Sales Org]                            NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Incoterms]                            NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Payment Terms]                        NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Shipping Condition]                   NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [SO Item Category]                     NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Plant ID]                             NVARCHAR(20)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Prepayment Block2]                    NVARCHAR(50)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Overall Block2]                       NVARCHAR(50)  NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Item Level Delivery Block2]           NVARCHAR(50)  NULL;
