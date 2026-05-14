using HMD_Cashflow.Data;
using HMD_Cashflow.Models;
using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Pages;

public class RunModel(ConfigService configSvc, AppDbContext db, EtlStatusService status) : PageModel
{
    public string?   LastUploadedFileName { get; set; }
    public DateTime? LastUploadedAt       { get; set; }
    public string?   LastUploadedBy       { get; set; }
    public string?   FileSource           { get; set; }
    public string?   SharePointFilePath   { get; set; }

    public List<EtlRunLog> RecentRuns { get; set; } = [];

    public async Task OnGetAsync()
    {
        var cfg = await configSvc.GetAsync();
        LastUploadedFileName = cfg.LastUploadedFileName;
        LastUploadedAt       = cfg.LastUploadedAt;
        LastUploadedBy       = cfg.LastUploadedBy;
        FileSource           = cfg.FileSource;
        SharePointFilePath   = cfg.SharePointFilePath;

        RecentRuns = await db.EtlRunLogs
            .OrderByDescending(r => r.StartedAt)
            .Take(10)
            .ToListAsync();
    }

    // GET /Run?handler=Status — small JSON poll endpoint for the status badge
    public IActionResult OnGetStatus()
    {
        return new JsonResult(new
        {
            isRunning    = status.IsRunning,
            runningSince = status.RunningSince,
            triggerType  = status.CurrentTriggerType,
            triggeredBy  = status.CurrentTriggeredBy
        });
    }
}
