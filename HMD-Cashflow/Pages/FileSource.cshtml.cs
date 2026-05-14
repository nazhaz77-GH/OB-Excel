using HMD_Cashflow.Models;
using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HMD_Cashflow.Pages;

[RequestSizeLimit(200 * 1024 * 1024)]          // 200 MB
[RequestFormLimits(MultipartBodyLengthLimit = 200 * 1024 * 1024)]
public class FileSourceModel(ConfigService configSvc, GraphApiService graphSvc) : PageModel
{
    [BindProperty]
    public AppConfig AppConfig { get; set; } = new();

    [BindProperty]
    public IFormFile? UploadedFile { get; set; }

    public async Task OnGetAsync()
    {
        AppConfig = await configSvc.GetAsync();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (UploadedFile != null && UploadedFile.Length > 0)
        {
            var ext = Path.GetExtension(UploadedFile.FileName).ToLowerInvariant();
            if (ext != ".xlsx" && ext != ".xlsb")
            {
                TempData["Error"] = "Only .xlsx and .xlsb files are supported.";
                return RedirectToPage();
            }

            // Save to a stable uploads folder so the path persists between requests
            var uploadsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "HMD-Cashflow", "uploads");
            Directory.CreateDirectory(uploadsDir);

            var fileName = "orderbook" + ext;
            var destPath = Path.Combine(uploadsDir, fileName);

            await using var fs = new FileStream(destPath, FileMode.Create, FileAccess.Write);
            await UploadedFile.CopyToAsync(fs);

            AppConfig.LocalFilePath        = destPath;
            AppConfig.LastUploadedFileName = UploadedFile.FileName;   // original name as user picked it
            AppConfig.LastUploadedAt       = DateTime.UtcNow;
            AppConfig.LastUploadedBy       = User.Identity?.Name;     // null until SSO is configured
        }

        await configSvc.SaveAsync(AppConfig);
        TempData["Message"] = "File source configuration saved.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostTestSharePointAsync()
    {
        var (success, message) = await graphSvc.TestConnectionAsync(
            AppConfig.SharePointSiteUrl  ?? "",
            AppConfig.SharePointFilePath ?? "");

        return new JsonResult(new { success, message });
    }
}
