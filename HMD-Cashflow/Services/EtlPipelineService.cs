using HMD_Cashflow.Data;
using HMD_Cashflow.Hubs;
using HMD_Cashflow.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Services;

public class EtlPipelineService(
    IServiceScopeFactory scopeFactory,
    GraphApiService graph,
    IHubContext<LogHub> hub,
    EtlStatusService status)
{
    // triggerType: 'Manual' | 'Scheduled'
    public async Task RunAsync(string? connectionId, string triggerType = "Manual", string? triggeredBy = null)
    {
        // Create a run-log row up front so we have an ID for the status service.
        // Use a short-lived scope just for this insert.
        EtlRunLog runLog;
        await using (var bootScope = scopeFactory.CreateAsyncScope())
        {
            var bootDb = bootScope.ServiceProvider.GetRequiredService<AppDbContext>();
            runLog = new EtlRunLog
            {
                StartedAt    = DateTime.UtcNow,
                TriggerType  = triggerType,
                TriggeredBy  = triggeredBy,
                Status       = "Running"
            };
            bootDb.EtlRunLogs.Add(runLog);
            await bootDb.SaveChangesAsync();
        }

        // Try to acquire the global ETL lock. If another run is in progress, log and bail.
        if (!status.TryBeginRun(triggerType, triggeredBy, runLog.Id))
        {
            await using var skipScope = scopeFactory.CreateAsyncScope();
            var skipDb = skipScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row    = await skipDb.EtlRunLogs.FindAsync(runLog.Id);
            if (row != null)
            {
                row.Status       = "Failed";
                row.EndedAt      = DateTime.UtcNow;
                row.ErrorMessage = "Skipped — another ETL run is already in progress.";
                row.DurationSeconds = 0;
                await skipDb.SaveChangesAsync();
            }
            await Broadcast("ERROR: Skipped — another ETL run is already in progress.");
            return;
        }

        var progress = new Progress<string>(msg => _ = Broadcast(msg));
        string? resolvedFileName = null;
        int? rowsLoaded = null, dupRows = null;
        string finalStatus = "Success";
        string? errorMessage = null;

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db    = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var excel = scope.ServiceProvider.GetRequiredService<ExcelService>();
            var sql   = scope.ServiceProvider.GetRequiredService<SqlBulkCopyService>();

            var appConfig = await db.AppConfigs.FirstOrDefaultAsync()
                ?? throw new InvalidOperationException("App configuration not found. Please configure the file source first.");

            var mappings = await db.FieldMappings.OrderBy(m => m.Id).ToListAsync();
            if (mappings.Count == 0)
                throw new InvalidOperationException("Field mappings not found. Please configure field mappings first.");

            Stream excelStream;

            if (appConfig.FileSource == "SharePoint")
            {
                if (string.IsNullOrWhiteSpace(appConfig.SharePointSiteUrl) ||
                    string.IsNullOrWhiteSpace(appConfig.SharePointFilePath))
                    throw new InvalidOperationException("SharePoint settings are incomplete. Please complete the file source configuration.");

                var (stream, name) = await graph.DownloadFileWithNameAsync(
                    appConfig.SharePointSiteUrl!, appConfig.SharePointFilePath!, progress);
                excelStream      = stream;
                resolvedFileName = name;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(appConfig.LocalFilePath) || !File.Exists(appConfig.LocalFilePath))
                    throw new FileNotFoundException(
                        $"Local file not found: '{appConfig.LocalFilePath}'. Please check the file source configuration.",
                        appConfig.LocalFilePath);

                await Broadcast($"Reading local file: {appConfig.LocalFilePath}");
                excelStream      = new FileStream(appConfig.LocalFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                resolvedFileName = appConfig.LastUploadedFileName ?? Path.GetFileName(appConfig.LocalFilePath);
            }

            await using (excelStream)
            {
                var dt = await excel.ReadAsync(excelStream, mappings, progress);

                // Note: FxRate and NetValue$ are no longer stored in ob.OB_Excel.
                // They are derived on-the-fly by ob.vw_OB_Excel_Enriched, which joins to ob.OB_FxRates.
                // Power BI and other consumers should query that view.

                var result = await sql.LoadAsync(dt, progress);
                rowsLoaded = result.LoadedRows;
                dupRows    = result.DuplicateRows;

                if (result.DuplicateRows > 0)
                    await Broadcast($"WARNING: {result.DuplicateRows:N0} rows with duplicate composite key values were held back. Review them on this page before they are discarded.");
            }

            // Stamp AppConfig with the file just loaded (for /api/orderbook/status + Power BI)
            if (!string.IsNullOrWhiteSpace(resolvedFileName))
                appConfig.LastUploadedFileName = resolvedFileName;
            appConfig.LastUploadedAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(triggeredBy))
                appConfig.LastUploadedBy = triggeredBy;
            await db.SaveChangesAsync();

            await Broadcast("ETL pipeline completed successfully.");
        }
        catch (Exception ex)
        {
            finalStatus  = "Failed";
            errorMessage = ex.Message;
            await Broadcast($"ERROR: {ex.Message}");
        }
        finally
        {
            // Update run-log row with the outcome
            try
            {
                await using var endScope = scopeFactory.CreateAsyncScope();
                var endDb = endScope.ServiceProvider.GetRequiredService<AppDbContext>();
                var row   = await endDb.EtlRunLogs.FindAsync(runLog.Id);
                if (row != null)
                {
                    row.EndedAt          = DateTime.UtcNow;
                    row.Status           = finalStatus;
                    row.RowsLoaded       = rowsLoaded;
                    row.DuplicateRows    = dupRows;
                    row.ResolvedFileName = resolvedFileName;
                    row.DurationSeconds  = (int)(row.EndedAt.Value - row.StartedAt).TotalSeconds;
                    row.ErrorMessage     = errorMessage;
                    await endDb.SaveChangesAsync();
                }
            }
            catch { /* never let the finally block throw */ }

            status.EndRun();
            await Broadcast("__ETL_STATUS_CHANGED__");  // marker so /Run page can refresh its badge
        }
    }

    // Broadcast log line to every connected SignalR client (so /Run page sees scheduled runs too).
    private Task Broadcast(string message)
    {
        return hub.Clients.All.SendAsync("ReceiveLog", $"[{DateTime.Now:HH:mm:ss}] {message}");
    }
}
