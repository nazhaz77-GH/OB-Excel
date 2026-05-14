using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HMD_Cashflow.Pages.Api;

// Public read-only status endpoint consumed by other apps.
// GET /api/orderbook/status
public class OrderBookStatusModel(ConfigService configSvc) : PageModel
{
    public async Task<IActionResult> OnGetAsync()
    {
        var cfg = await configSvc.GetAsync();

        return new JsonResult(new
        {
            fileName           = cfg.LastUploadedFileName,
            uploadedAt         = cfg.LastUploadedAt,                   // ISO-8601 UTC
            uploadedBy         = cfg.LastUploadedBy,
            fileSource         = cfg.FileSource,                       // "Local" | "SharePoint"
            sharePointSiteUrl  = cfg.FileSource == "SharePoint" ? cfg.SharePointSiteUrl  : null,
            sharePointFilePath = cfg.FileSource == "SharePoint" ? cfg.SharePointFilePath : null
        });
    }
}
