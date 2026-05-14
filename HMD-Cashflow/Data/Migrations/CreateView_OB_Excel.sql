-- Enriched view over ob.OB_Excel.
-- All derived/computed columns live here so business rules stay in one place
-- and Power BI / downstream consumers always read fresh values.
--
-- IMPORTANT: Power BI and any downstream queries should point at this view, NOT at ob.OB_Excel directly,
-- to get FxRate, NetValue$, IsBacklog, and any future derivations.

IF OBJECT_ID('ob.vw_OB_Excel', 'V') IS NOT NULL
    DROP VIEW [ob].[vw_OB_Excel];
GO

CREATE VIEW [ob].[vw_OB_Excel] AS
SELECT
    e.*,

    -- ── FX enrichment (joined from ob.OB_FxRates) ─────────────────────────────
    fx.RateToUSD                                                AS [FxRate],
    CASE
        WHEN fx.RateToUSD IS NOT NULL
        THEN ROUND(e.[Net Value] * fx.RateToUSD, 2)
        ELSE NULL
    END                                                         AS [NetValue$],

    -- ── IsBacklog ─────────────────────────────────────────────────────────────
    -- An order line is backlog if it was supposed to ship already (past PGI Date - 2 days),
    -- has no allocation block or rejection reason, and hasn't been invoiced yet
    -- (confirmed quantity still sitting undelivered).
    CASE
        WHEN e.[PGI Date] < DATEADD(day, -2, CAST(GETUTCDATE() AS DATE))
         AND (e.[Allocation Block] IS NULL OR LTRIM(RTRIM(e.[Allocation Block])) = '')
         AND (e.[Rejection Reason] IS NULL OR LTRIM(RTRIM(e.[Rejection Reason])) = '')
         AND COALESCE(e.[Invoiced Quantity], 0) = 0
        THEN 'Backlog'
        ELSE NULL
    END                                                         AS [IsBacklog]

FROM [ob].[OB_Excel] e
LEFT JOIN [ob].[OB_FxRates] fx
       ON fx.Currency = e.[Transactional Currency for Net Value];
GO
