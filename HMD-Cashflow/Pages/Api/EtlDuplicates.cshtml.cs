using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OfficeOpenXml;
using System.Data;

namespace HMD_Cashflow.Pages.Api;

[IgnoreAntiforgeryToken]
public class EtlDuplicatesModel(SqlBulkCopyService sql) : PageModel
{
    public void OnGet() { }

    // GET /api/etlduplicates?handler=Data
    // Returns duplicate rows grouped by Seeker as JSON, with diff info
    public async Task<IActionResult> OnGetDataAsync()
    {
        var dt = await sql.GetDuplicatesAsync();
        if (dt.Rows.Count == 0)
            return new JsonResult(new { groups = Array.Empty<object>() });

        // Get all column names except metadata columns
        var metaCols = new HashSet<string> { "DupId", "RunId", "RowNum" };
        var dataCols = dt.Columns.Cast<DataColumn>()
            .Where(c => !metaCols.Contains(c.ColumnName))
            .Select(c => c.ColumnName)
            .ToList();

        // Group by composite PK: Seeker + Material Code + Ext. Delivery ID + Outbound Delivery
        var groups = dt.Rows.Cast<DataRow>()
            .GroupBy(r => $"{r["Seeker"]}||{r["Material Code"]}||{r["Ext. Delivery ID"]}||{r["Outbound Delivery"]}")
            .Select(g =>
            {
                var rows = g.ToList();

                // Compute which columns differ across rows in this group
                var diffCols = dataCols.Where(col =>
                {
                    var vals = rows.Select(r => r[col]?.ToString() ?? "").Distinct().ToList();
                    return vals.Count > 1;
                }).ToHashSet();

                var parts = g.Key.Split("||");
                return new
                {
                    seeker = $"Seeker: {parts[0]} | Material: {parts[1]} | Ext.Del: {parts[2]} | OB Del: {parts[3]}",
                    diffCols = diffCols.ToList(),
                    rows     = rows.Select(r => new
                    {
                        dupId  = (int)r["DupId"],
                        rowNum = (int)r["RowNum"],
                        values = dataCols.ToDictionary(
                            col => col,
                            col => r[col] == DBNull.Value ? null : r[col]?.ToString())
                    }).ToList()
                };
            }).ToList();

        return new JsonResult(new { groups });
    }

    // POST /api/etlduplicates?handler=Resolve
    // Body: { keep: [dupId, ...], remove: [dupId, ...] }
    public async Task<IActionResult> OnPostResolveAsync([FromBody] ResolveRequest req)
    {
        if (req.Keep?.Count > 0)
            await sql.CommitResolvedAsync(req.Keep);
        if (req.Remove?.Count > 0)
            await sql.DeleteDuplicatesAsync(req.Remove);
        return new JsonResult(new { success = true });
    }

    // GET /api/etlduplicates?handler=Download
    public async Task<IActionResult> OnGetDownloadAsync()
    {
        var dt = await sql.GetDuplicatesAsync();

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        using var pkg = new ExcelPackage();
        var ws = pkg.Workbook.Worksheets.Add("Duplicates");

        // Headers
        var cols = dt.Columns.Cast<DataColumn>().ToList();
        for (int c = 0; c < cols.Count; c++)
            ws.Cells[1, c + 1].Value = cols[c].ColumnName;

        // Data
        for (int r = 0; r < dt.Rows.Count; r++)
            for (int c = 0; c < cols.Count; c++)
            {
                var val = dt.Rows[r][c];
                ws.Cells[r + 2, c + 1].Value = val == DBNull.Value ? null : val;
            }

        ws.Cells[1, 1, 1, cols.Count].Style.Font.Bold = true;
        ws.Cells.AutoFitColumns(8, 40);

        var bytes = await pkg.GetAsByteArrayAsync();
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"OB_Duplicates_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }
}

public class ResolveRequest
{
    public List<int> Keep   { get; set; } = [];
    public List<int> Remove { get; set; } = [];
}
