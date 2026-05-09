using ExcelDataReader;
using HMD_Cashflow.Models;
using HMD_Cashflow.Pages;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;

namespace HMD_Cashflow.Services;

public class ExcelService
{
    private const string TargetSheet = "OB Raw";

    private static readonly HashSet<string> DateColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "Requested Date (Header)", "Requested Delivery Date (Item)", "PGI Date",
        "Sales Order Created On", "Customer Reference Date", "Shipment Date",
        "Inv created on date", "Billing Date", "Proforma Invoice Date", "PO Creation Date"
    };

    private static readonly HashSet<string> BitColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "> 7 Days", "Block status", "Vendor allocation Check"
    };

    private static readonly HashSet<string> IntColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "Requested Quantity", "Confirmed Quantity", "Delivered Quantity", "Invoiced Quantity",
        "Ordered Quantity", "ODM Delivered Quantity", "ODM Invoiced Quantity",
        "Confirmed-Delivered", "Month"
    };

    private static readonly HashSet<string> DecimalColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "Net Value", "Gross Value", "Tax Amount", "Unit Price", "Pricing Unit (PC)"
    };

    private enum ColType { Text, Date, Bit, Int, Decimal }

    // ── Public API ────────────────────────────────────────────────────────────

    public async Task<string[]> GetColumnNamesAsync(Stream excelStream)
    {
        using var ms = new MemoryStream();
        await excelStream.CopyToAsync(ms);
        ms.Position = 0;
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var cfg = new ExcelReaderConfiguration { LeaveOpen = false };
        using var reader = ExcelReaderFactory.CreateReader(ms, cfg);
        SeekToTargetSheet(reader);
        return ExtractHeaders(reader);
    }

    public async Task<DataTable> ReadAsync(
        Stream excelStream,
        List<FieldMapping> mappings,
        IProgress<string>? progress = null)
    {
        using var ms = new MemoryStream();
        await excelStream.CopyToAsync(ms);
        ms.Position = 0;

        progress?.Report("Excel file opened. Reading headers…");

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var cfg = new ExcelReaderConfiguration { LeaveOpen = false };
        using var reader = ExcelReaderFactory.CreateReader(ms, cfg);

        SeekToTargetSheet(reader);

        // Single pass: read header row first, then continue with data rows
        var headers = ExtractHeaders(reader); // advances past row 1

        var headerLookup = BuildHeaderLookup(headers);
        var resolved = ResolveMappings(mappings, headerLookup);

        var seekerOk = resolved.Any(r =>
            r.SqlColumnName.Equals("Seeker", StringComparison.OrdinalIgnoreCase) &&
            r.ExcelColumnIndex >= 0);

        if (!seekerOk)
            throw new InvalidOperationException(
                "Required column 'Seeker' could not be matched in the Excel file. Load aborted. " +
                "Please correct the mapping on the Field Mapping page.");

        // Pre-compute: for each resolved mapping, what 0-based reader index and ColType
        int colCount = resolved.Count;
        int[] readerIdx  = new int[colCount];     // -1 = missing
        ColType[] types  = new ColType[colCount];
        string[] sqlNames = new string[colCount];

        for (int i = 0; i < colCount; i++)
        {
            var r = resolved[i];
            readerIdx[i]  = r.ExcelColumnIndex - 1; // convert 1-based → 0-based; -1 stays -1
            sqlNames[i]   = r.SqlColumnName;
            types[i]      = GetColType(r.SqlColumnName);
        }

        var dt = new DataTable();
        foreach (var name in sqlNames)
            dt.Columns.Add(name);

        progress?.Report("Reading rows…");
        dt.BeginLoadData();

        int rowCount = 0;
        var rowBuf = new object[colCount];

        while (reader.Read())
        {
            for (int i = 0; i < colCount; i++)
            {
                int idx = readerIdx[i];
                rowBuf[i] = idx < 0 ? DBNull.Value : ParseValue(reader.GetValue(idx), types[i]);
            }

            dt.LoadDataRow(rowBuf, LoadOption.Upsert);
            rowCount++;

            if (rowCount % 5000 == 0)
                progress?.Report($"  {rowCount:N0} rows read…");
        }

        dt.EndLoadData();
        progress?.Report($"Excel read complete. {dt.Rows.Count:N0} rows loaded.");
        return dt;
    }

    public List<ValidationResult> ValidateMappings(List<FieldMapping> mappings, string[] excelHeaders)
    {
        var headerLookup = BuildHeaderLookup(excelHeaders);
        var resolved = ResolveMappings(mappings, headerLookup);
        var results = new List<ValidationResult>();

        foreach (var r in resolved)
        {
            MatchStatus status;
            string message;

            if (r.MatchType == MatchType.Exact)
            {
                status  = MatchStatus.Exact;
                message = "OK";
            }
            else if (r.MatchType == MatchType.Slight)
            {
                status  = MatchStatus.Slight;
                message = $"Slight mismatch: Excel has '{r.ActualExcelHeader}', mapping expects '{r.ExcelColumnName}'. Click Accept to use '{r.ActualExcelHeader}'.";
            }
            else if (r.SqlColumnName.Equals("Seeker", StringComparison.OrdinalIgnoreCase))
            {
                status  = MatchStatus.Missing;
                message = $"ERROR: Required column 'Seeker' (mapped as '{r.ExcelColumnName}') not found in Excel. Load is blocked.";
            }
            else
            {
                status  = MatchStatus.Missing;
                message = $"Column '{r.ExcelColumnName}' not found in Excel. Click Accept to load NULL for '{r.SqlColumnName}'.";
            }

            results.Add(new ValidationResult
            {
                SqlColumnName     = r.SqlColumnName,
                ExcelColumnName   = r.ExcelColumnName,
                ActualExcelHeader = r.ActualExcelHeader,
                IsMatch           = r.MatchType == MatchType.Exact,
                Status            = status,
                Message           = message
            });
        }

        return results;
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static void SeekToTargetSheet(IExcelDataReader reader)
    {
        // Advance to "OB Raw"; if not found the reader stays on sheet 1 (already there)
        if (reader.Name.Equals(TargetSheet, StringComparison.OrdinalIgnoreCase)) return;
        while (reader.NextResult())
        {
            if (reader.Name.Equals(TargetSheet, StringComparison.OrdinalIgnoreCase)) return;
        }
        // Not found — reset is not possible; caller must create a new reader on position 0.
        // In practice CreateReader starts on sheet 1 so just returning here is the fallback.
    }

    private static string[] ExtractHeaders(IExcelDataReader reader)
    {
        if (!reader.Read()) return [];
        var headers = new string[reader.FieldCount];
        for (int i = 0; i < reader.FieldCount; i++)
            headers[i] = reader.GetValue(i)?.ToString()?.Trim() ?? "";
        return headers;
    }

    private static Dictionary<(string, int), int> BuildHeaderLookup(string[] headers)
    {
        var lookup = new Dictionary<(string, int), int>();
        var occ    = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < headers.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(headers[i])) continue;
            var norm = Normalise(headers[i]);
            occ.TryGetValue(norm, out int count);
            occ[norm] = ++count;
            lookup[(norm, count)] = i + 1; // 1-based
        }

        return lookup;
    }

    private static List<ResolvedMapping> ResolveMappings(
        List<FieldMapping> mappings,
        Dictionary<(string, int), int> headerLookup)
    {
        var resolved = new List<ResolvedMapping>(mappings.Count);

        foreach (var m in mappings)
        {
            var normExpected = Normalise(m.ExcelColumnName);
            int occ = m.OccurrenceIndex;

            if (headerLookup.TryGetValue((normExpected, occ), out int colIdx))
            {
                resolved.Add(new ResolvedMapping(m.SqlColumnName, m.ExcelColumnName, m.ExcelColumnName, colIdx, MatchType.Exact));
                continue;
            }

            var stripped = Strip(m.ExcelColumnName);
            var slightMatch = headerLookup
                .FirstOrDefault(kv => kv.Key.Item2 == occ && Strip(kv.Key.Item1) == stripped);

            if (slightMatch.Value > 0)
            {
                resolved.Add(new ResolvedMapping(m.SqlColumnName, m.ExcelColumnName, slightMatch.Key.Item1, slightMatch.Value, MatchType.Slight));
                continue;
            }

            resolved.Add(new ResolvedMapping(m.SqlColumnName, m.ExcelColumnName, "", -1, MatchType.Missing));
        }

        return resolved;
    }

    private static ColType GetColType(string sqlColumnName)
    {
        if (DateColumns.Contains(sqlColumnName))    return ColType.Date;
        if (BitColumns.Contains(sqlColumnName))     return ColType.Bit;
        if (IntColumns.Contains(sqlColumnName))     return ColType.Int;
        if (DecimalColumns.Contains(sqlColumnName)) return ColType.Decimal;
        return ColType.Text;
    }

    private static object ParseValue(object? raw, ColType type)
    {
        if (raw == null) return DBNull.Value;

        switch (type)
        {
            case ColType.Date:
                if (raw is DateTime dt) return dt;
                if (raw is double d && d > 0) return DateTime.FromOADate(d);
                if (DateTime.TryParse(raw.ToString(), out var parsed)) return parsed;
                return DBNull.Value;

            case ColType.Bit:
                if (raw is bool b) return b;
                var s = raw.ToString()!;
                if (s.Equals("TRUE",  StringComparison.OrdinalIgnoreCase) || s == "1") return true;
                if (s.Equals("FALSE", StringComparison.OrdinalIgnoreCase) || s == "0") return false;
                return DBNull.Value;

            case ColType.Int:
                if (raw is double dbl)  return (int)dbl;
                if (raw is long lng)    return (int)lng;
                if (int.TryParse(raw.ToString(), out int iv)) return iv;
                return DBNull.Value;

            case ColType.Decimal:
                if (raw is double dbl2) return (decimal)dbl2;
                if (decimal.TryParse(raw.ToString(), out decimal dec)) return dec;
                return DBNull.Value;

            default:
                var str = raw.ToString()?.Trim() ?? "";
                return str.Length == 0 ? DBNull.Value : (object)str;
        }
    }

    private static string Normalise(string s) => s.Trim().ToLowerInvariant();

    private static string Strip(string s) =>
        Regex.Replace(s.ToLowerInvariant(), @"[\s\p{P}]", "");

    // ── Internal types ────────────────────────────────────────────────────────

    private sealed record ResolvedMapping(
        string SqlColumnName,
        string ExcelColumnName,
        string ActualExcelHeader,
        int    ExcelColumnIndex,
        MatchType MatchType);

    private enum MatchType { Exact, Slight, Missing }
}
