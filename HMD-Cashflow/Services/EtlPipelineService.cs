using HMD_Cashflow.Data;
using HMD_Cashflow.Hubs;
using HMD_Cashflow.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Services;

public class EtlPipelineService(
    IServiceScopeFactory scopeFactory,
    GraphApiService graph,
    IHubContext<LogHub> hub)
{
    public async Task RunAsync(string connectionId)
    {
        var progress = new Progress<string>(msg => SendLog(connectionId, msg));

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

                excelStream = await graph.DownloadFileAsync(
                    appConfig.SharePointSiteUrl!, appConfig.SharePointFilePath!, progress);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(appConfig.LocalFilePath) || !File.Exists(appConfig.LocalFilePath))
                    throw new FileNotFoundException(
                        $"Local file not found: '{appConfig.LocalFilePath}'. Please check the file source configuration.",
                        appConfig.LocalFilePath);

                SendLog(connectionId, $"Reading local file: {appConfig.LocalFilePath}");
                excelStream = new FileStream(appConfig.LocalFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            }

            await using (excelStream)
            {
                var dt     = await excel.ReadAsync(excelStream, mappings, progress);
                var result = await sql.LoadAsync(dt, progress);

                if (result.DuplicateRows > 0)
                    SendLog(connectionId, $"WARNING: {result.DuplicateRows:N0} rows with duplicate Seeker values were held back. Review them on this page before they are discarded.");
            }

            SendLog(connectionId, "ETL pipeline completed successfully.");
        }
        catch (Exception ex)
        {
            SendLog(connectionId, $"ERROR: {ex.Message}");
        }
    }

    private void SendLog(string connectionId, string message)
    {
        _ = hub.Clients.Client(connectionId)
            .SendAsync("ReceiveLog", $"[{DateTime.Now:HH:mm:ss}] {message}");
    }
}
