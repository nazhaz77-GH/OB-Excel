using HMD_Cashflow.Data;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Services;

// Background hosted service. Ticks every 30 seconds.
// For each enabled schedule slot, fires the ETL once per UTC day if the slot time has been reached.
public class ScheduledEtlService(
    IServiceScopeFactory scopeFactory,
    EtlPipelineService etl,
    EtlStatusService status,
    ILogger<ScheduledEtlService> logger) : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ScheduledEtlService started. Tick every {Seconds}s.", TickInterval.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Scheduler tick failed");
            }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (TaskCanceledException) { break; }
        }

        logger.LogInformation("ScheduledEtlService stopping.");
    }

    private async Task TickAsync()
    {
        // Skip if ETL is currently running — scheduler is patient.
        if (status.IsRunning) return;

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Honour the master switch — skip the entire tick if scheduling is paused.
        var cfg = await db.AppConfigs.FirstOrDefaultAsync();
        if (cfg is null || !cfg.ScheduleEnabled) return;

        var nowUtc  = DateTime.UtcNow;
        var todayUtc = nowUtc.Date;

        var slots = await db.ScheduleSlots.Where(s => s.IsEnabled).ToListAsync();

        foreach (var slot in slots)
        {
            var slotTimeToday = todayUtc + slot.TimeUtc;            // today at the slot's time-of-day
            var lastRunDate   = slot.LastRunAt?.Date ?? DateTime.MinValue;

            // Fire if: (a) we've crossed the slot time today AND (b) this slot hasn't already fired today
            if (nowUtc >= slotTimeToday && lastRunDate < todayUtc)
            {
                logger.LogInformation("Scheduled slot #{Id} ({Time} UTC) firing now.", slot.Id, slot.TimeUtc);

                // Mark slot as fired BEFORE running, so we don't double-fire if the run takes a while.
                slot.LastRunAt = nowUtc;
                await db.SaveChangesAsync();

                // Fire and forget — RunAsync writes its own EtlRunLog row and broadcasts via SignalR.
                _ = Task.Run(() => etl.RunAsync(
                    connectionId: null,
                    triggerType:  "Scheduled",
                    triggeredBy:  null));

                // Only fire one slot per tick to keep things tidy.
                return;
            }
        }
    }
}
