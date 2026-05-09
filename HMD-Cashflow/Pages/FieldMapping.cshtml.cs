using HMD_Cashflow.Data;
using HMD_Cashflow.Models;
using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Pages;

public class FieldMappingModel(AppDbContext db, ExcelService excelService, ConfigService configSvc) : PageModel
{
    [BindProperty]
    public List<FieldMapping> Mappings { get; set; } = [];

    public List<ValidationResult> ValidationResults { get; set; } = [];
    public string? CurrentFilePath { get; set; }

    public async Task OnGetAsync()
    {
        Mappings = await db.FieldMappings.OrderBy(m => m.Id).ToListAsync();
        var cfg = await configSvc.GetAsync();
        CurrentFilePath = cfg.FileSource == "Local" ? cfg.LocalFilePath : null;
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        db.FieldMappings.UpdateRange(Mappings);
        await db.SaveChangesAsync();
        TempData["Message"] = "Field mappings saved.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostValidateAsync()
    {
        Mappings = await db.FieldMappings.OrderBy(m => m.Id).ToListAsync();
        var cfg = await configSvc.GetAsync();
        CurrentFilePath = cfg.FileSource == "Local" ? cfg.LocalFilePath : null;

        if (string.IsNullOrWhiteSpace(CurrentFilePath) || !System.IO.File.Exists(CurrentFilePath))
        {
            TempData["Error"] = "No local file is configured. Upload a file on the File Source page first.";
            return Page();
        }

        await using var fs = new FileStream(CurrentFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var excelHeaders = await excelService.GetColumnNamesAsync(fs);

        ValidationResults = excelService.ValidateMappings(Mappings, excelHeaders);
        return Page();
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
