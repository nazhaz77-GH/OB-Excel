-- Stores up to 5 daily UTC time slots at which the ETL runs automatically.
-- Application enforces the 5-slot maximum; DB does not.

IF OBJECT_ID('ob.OB_ScheduleSlot', 'U') IS NULL
CREATE TABLE [ob].[OB_ScheduleSlot] (
    [Id]         INT IDENTITY(1,1) PRIMARY KEY,
    [TimeUtc]    TIME(0)       NOT NULL,
    [Label]      NVARCHAR(50)  NULL,                              -- e.g. "Morning", "Mid-day"
    [IsEnabled]  BIT           NOT NULL DEFAULT 1,
    [LastRunAt] DATETIME2     NULL,                              -- last UTC time this slot triggered an ETL
    [CreatedAt]  DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedAt]  DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    [UpdatedBy]  NVARCHAR(200) NULL
);
