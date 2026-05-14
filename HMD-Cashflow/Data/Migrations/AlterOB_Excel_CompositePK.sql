-- Change primary key on ob.OB_Excel to (Seeker, Material Code, Ext. Delivery ID, Outbound Delivery)

-- Truncate both tables first
TRUNCATE TABLE [ob].[OB_ExcelDuplicates];
TRUNCATE TABLE [ob].[OB_Excel];

-- Drop existing PK
ALTER TABLE [ob].[OB_Excel] DROP CONSTRAINT PK_OB_Excel;

-- Make all 4 PK columns NOT NULL (Seeker and Material Code are already NOT NULL)
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Ext. Delivery ID]   NVARCHAR(50) NOT NULL;
ALTER TABLE [ob].[OB_Excel] ALTER COLUMN [Outbound Delivery]  NVARCHAR(20) NOT NULL;

-- Add composite PK
ALTER TABLE [ob].[OB_Excel]
    ADD CONSTRAINT PK_OB_Excel
    PRIMARY KEY ([Seeker], [Material Code], [Ext. Delivery ID], [Outbound Delivery]);
