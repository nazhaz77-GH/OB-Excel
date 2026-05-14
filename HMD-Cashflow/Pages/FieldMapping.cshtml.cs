using HMD_Cashflow.Data;
using HMD_Cashflow.Models;
using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Pages;

public class FieldMappingModel(
    AppDbContext db,
    ExcelService excelService,
    ConfigService configSvc,
    GraphApiService graphSvc) : PageModel
{
    [BindProperty]
    public List<FieldMapping> Mappings { get; set; } = [];

    public List<ValidationResult> ValidationResults { get; set; } = [];

    // Used by the UI to decide whether to enable Validate and what label to show
    public string? CurrentFileSource { get; set; }   // "Local" or "SharePoint"
    public string? CurrentFileLabel  { get; set; }   // file name to display
    public bool    CanValidate       { get; set; }   // true when a usable file is configured

    public async Task OnGetAsync()
    {
        Mappings = await db.FieldMappings.OrderBy(m => m.Id).ToListAsync();
        await PopulateFileContextAsync();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        // Only the ExcelColumnName is editable from the UI.
        // IsRequired, SqlColumnName, OccurrenceIndex are system-controlled — never overwritten from form posts.
        var existing = await db.FieldMappings.ToListAsync();
        var byId     = existing.ToDictionary(m => m.Id);

        foreach (var posted in Mappings)
        {
            if (byId.TryGetValue(posted.Id, out var row))
                row.ExcelColumnName = posted.ExcelColumnName ?? "";
        }

        await db.SaveChangesAsync();
        TempData["Message"] = "Field mappings saved.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostValidateAsync()
    {
        Mappings = await db.FieldMappings.OrderBy(m => m.Id).ToListAsync();
        var cfg = await configSvc.GetAsync();
        await PopulateFileContextAsync();

        Stream? excelStream = null;
        try
        {
            if (cfg.FileSource == "SharePoint")
            {
                if (string.IsNullOrWhiteSpace(cfg.SharePointSiteUrl) ||
                    string.IsNullOrWhiteSpace(cfg.SharePointFilePath))
                {
                    TempData["Error"] = "SharePoint settings are incomplete. Please complete the file source configuration.";
                    return Page();
                }

                excelStream = await graphSvc.DownloadFileAsync(
                    cfg.SharePointSiteUrl!, cfg.SharePointFilePath!);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(cfg.LocalFilePath) || !System.IO.File.Exists(cfg.LocalFilePath))
                {
                    TempData["Error"] = "No local file is configured. Upload a file on the File Source page first.";
                    return Page();
                }

                excelStream = new FileStream(cfg.LocalFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            }

            var excelHeaders   = await excelService.GetColumnNamesAsync(excelStream);
            ValidationResults  = excelService.ValidateMappings(Mappings, excelHeaders);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Validation failed: {ex.Message}";
        }
        finally
        {
            if (excelStream != null) await excelStream.DisposeAsync();
        }

        return Page();
    }

    private async Task PopulateFileContextAsync()
    {
        var cfg = await configSvc.GetAsync();
        CurrentFileSource = cfg.FileSource;

        if (cfg.FileSource == "SharePoint")
        {
            var hasConfig = !string.IsNullOrWhiteSpace(cfg.SharePointSiteUrl)
                         && !string.IsNullOrWhiteSpace(cfg.SharePointFilePath);
            CanValidate      = hasConfig;
            CurrentFileLabel = hasConfig
                ? System.IO.Path.GetFileName(cfg.SharePointFilePath!.TrimEnd('/'))
                : null;
        }
        else
        {
            var hasFile = !string.IsNullOrWhiteSpace(cfg.LocalFilePath) && System.IO.File.Exists(cfg.LocalFilePath);
            CanValidate      = hasFile;
            CurrentFileLabel = hasFile ? System.IO.Path.GetFileName(cfg.LocalFilePath!) : null;
        }
    }

    public async Task<IActionResult> OnPostAcceptAsync(int id, string acceptedExcelName)
    {
        var mapping = await db.FieldMappings.FindAsync(id);
        if (mapping != null)
        {
            mapping.ExcelColumnName = acceptedExcelName;
            await db.SaveChangesAsync();
        }
        return new JsonResult(new { success = true });
    }
}

public class ValidationResult
{
    public string SqlColumnName     { get; set; } = "";
    public string ExcelColumnName   { get; set; } = "";
    public string ActualExcelHeader { get; set; } = "";
    public bool   IsMatch           { get; set; }
    public MatchStatus Status       { get; set; }
    public string Message           { get; set; } = "";
}

public enum MatchStatus { Exact, Slight, Missing }
