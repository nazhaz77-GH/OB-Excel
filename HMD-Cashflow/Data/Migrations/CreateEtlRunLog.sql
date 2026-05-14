-- Per-run audit trail. One row per ETL invocation (manual or scheduled).
-- Drives the "Recent runs" panel on /Run and the live status badge.

IF OBJECT_ID('ob.OB_EtlRunLog', 'U') IS NULL
CREATE TABLE [ob].[OB_EtlRunLog] (
    [Id]                INT IDENTITY(1,1) PRIMARY KEY,
    [StartedAt]         DATETIME2     NOT NULL,
    [EndedAt]           DATETIME2     NULL,
    [TriggerType]       NVARCHAR(20)  NOT NULL,  -- 'Manual' | 'Scheduled'
    [TriggeredBy]       NVARCHAR(200) NULL,      -- UPN for manual; NULL for scheduled
    [Status]            NVARCHAR(20)  NOT NULL,  -- 'Running' | 'Success' | 'Failed'
    [RowsLoaded]        INT           NULL,
    [DuplicateRows]     INT           NULL,
    [ResolvedFileName]  NVARCHAR(500) NULL,      -- the actual file used (after wildcard resolution)
    [DurationSeconds]   INT           NULL,
    [ErrorMessage]      NVARCHAR(MAX) NULL
);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OB_EtlRunLog_StartedAt')
    CREATE INDEX [IX_OB_EtlRunLog_StartedAt] ON [ob].[OB_EtlRunLog]([StartedAt] DESC);
