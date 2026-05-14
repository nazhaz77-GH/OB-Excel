-- Master kill switch for the ETL scheduler.
-- When 0, the background ScheduledEtlService skips all processing regardless of individual slot states.

IF COL_LENGTH('ob.OB_AppConfig', 'ScheduleEnabled') IS NULL
    ALTER TABLE [ob].[OB_AppConfig] ADD [ScheduleEnabled] BIT NOT NULL CONSTRAINT [DF_OB_AppConfig_ScheduleEnabled] DEFAULT 1;
