using Microsoft.Data.SqlClient;
using System.Data;

namespace HMD_Cashflow.Services;

public record BulkLoadResult(int LoadedRows, int DuplicateRows, DateTime RunId);

public class SqlBulkCopyService(IConfiguration config)
{
    private readonly string _connectionString = config.GetConnectionString("SqlServer")
        ?? throw new InvalidOperationException("SqlServer connection string is missing.");

    private const string MainTable  = "ob.OB_Excel";
    private const string DupTable   = "ob.OB_ExcelDuplicates";

    public async Task<BulkLoadResult> LoadAsync(DataTable dt, IProgress<string>? progress = null)
    {
        if (dt.Rows.Count == 0)
        {
            progress?.Report("No rows to load — skipping bulk copy.");
            return new BulkLoadResult(0, 0, DateTime.UtcNow);
        }

        var runId = DateTime.UtcNow;

        // PK columns must not be null — replace DBNull with empty string before split
        foreach (DataRow row in dt.Rows)
        {
            if (row["Ext. Delivery ID"]  == DBNull.Value) row["Ext. Delivery ID"]  = "";
            if (row["Outbound Delivery"] == DBNull.Value) row["Outbound Delivery"] = "";
        }

        // Split into clean rows (unique composite key) and duplicate rows
        var (cleanDt, dupDt) = SplitDuplicates(dt, runId);

        progress?.Report($"Connecting to SQL Server…");
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();

        // Truncate and load main table
        progress?.Report($"Truncating {MainTable}…");
        await using (var cmd = new SqlCommand($"TRUNCATE TABLE {Sanitise(MainTable)}", conn))
            await cmd.ExecuteNonQueryAsync();

        progress?.Report($"Bulk loading {cleanDt.Rows.Count:N0} rows into {MainTable}…");
        await BulkCopy(conn, cleanDt, Sanitise(MainTable));

        // Truncate duplicates table and load current run's duplicates
        await using (var cmd = new SqlCommand($"TRUNCATE TABLE {Sanitise(DupTable)}", conn))
            await cmd.ExecuteNonQueryAsync();

        if (dupDt.Rows.Count > 0)
        {
            progress?.Report($"Saving {dupDt.Rows.Count:N0} duplicate rows to {DupTable} for review…");
            await BulkCopy(conn, dupDt, Sanitise(DupTable));
        }

        progress?.Report($"Load complete. {cleanDt.Rows.Count:N0} rows loaded into {MainTable}." +
            (dupDt.Rows.Count > 0 ? $" {dupDt.Rows.Count:N0} duplicate rows held for review." : ""));

        return new BulkLoadResult(cleanDt.Rows.Count, dupDt.Rows.Count, runId);
    }

    // Inserts rows from the duplicates review back into the main table after user resolves them
    public async Task CommitResolvedAsync(List<int> dupIdsToKeep)
    {
        if (dupIdsToKeep.Count == 0) return;

        var ids = string.Join(",", dupIdsToKeep);
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();

        // Build dynamic INSERT SELECT from duplicates to main table for selected rows
        var sql = $@"
            INSERT INTO {Sanitise(MainTable)} (
                {GetColumnList()}
            )
            SELECT {GetColumnList()}
            FROM {Sanitise(DupTable)}
            WHERE [DupId] IN ({ids});

            DELETE FROM {Sanitise(DupTable)} WHERE [DupId] IN ({ids});";

        await using var cmd = new SqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteDuplicatesAsync(List<int> dupIds)
    {
        if (dupIds.Count == 0) return;
        var ids = string.Join(",", dupIds);
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            $"DELETE FROM {Sanitise(DupTable)} WHERE [DupId] IN ({ids})", conn);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<DataTable> GetDuplicatesAsync()
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            $"SELECT * FROM {Sanitise(DupTable)} ORDER BY [Seeker], [Material Code], [Ext. Delivery ID], [Outbound Delivery], [RowNum]", conn);
        var dt = new DataTable();
        await using var reader = await cmd.ExecuteReaderAsync();
        dt.Load(reader);
        return dt;
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static (DataTable clean, DataTable dup) SplitDuplicates(DataTable source, DateTime runId)
    {
        // Find all (Seeker, Material Code) combinations that appear more than once
        var keyCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (DataRow row in source.Rows)
        {
            var key = CompositeKey(row);
            keyCounts.TryGetValue(key, out int c);
            keyCounts[key] = c + 1;
        }

        var dupKeys = new HashSet<string>(
            keyCounts.Where(kv => kv.Value > 1).Select(kv => kv.Key),
            StringComparer.OrdinalIgnoreCase);

        // Build clean table (same schema as source)
        var clean = source.Clone();

        // Build dup table (source columns + DupId identity is in SQL, add RunId + RowNum here)
        var dup = source.Clone();
        dup.Columns.Add("RunId",  typeof(DateTime));
        dup.Columns.Add("RowNum", typeof(int));

        var rowNums = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (DataRow row in source.Rows)
        {
            var key = CompositeKey(row);
            if (dupKeys.Contains(key))
            {
                rowNums.TryGetValue(key, out int rn);
                rn++;
                rowNums[key] = rn;

                var dupRow = dup.NewRow();
                foreach (DataColumn col in source.Columns)
                    dupRow[col.ColumnName] = row[col.ColumnName];
                dupRow["RunId"]  = runId;
                dupRow["RowNum"] = rn;
                dup.Rows.Add(dupRow);
            }
            else
            {
                clean.ImportRow(row);
            }
        }

        return (clean, dup);
    }

    private static string CompositeKey(DataRow row)
    {
        var seeker   = row["Seeker"]?.ToString()           ?? "";
        var material = row["Material Code"]?.ToString()    ?? "";
        var extDel   = row["Ext. Delivery ID"]?.ToString() ?? "";
        var outDel   = row["Outbound Delivery"]?.ToString() ?? "";
        return $"{seeker}||{material}||{extDel}||{outDel}";
    }

    private static async Task BulkCopy(SqlConnection conn, DataTable dt, string targetTable)
    {
        using var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.TableLock, null)
        {
            DestinationTableName = targetTable,
            BatchSize            = 5000,
            BulkCopyTimeout      = 600
        };
        foreach (DataColumn col in dt.Columns)
            bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
        await bulk.WriteToServerAsync(dt);
    }

    private static string GetColumnList() => @"
        [Seeker],[Sales Order Type],[Sales Order],[Sales Order Item],[External Reference],
        [Sales Org],[Sales Organization],[Sold-To Party],[Sold-To Name],[Country Code of Sold-To],
        [Country of Sold-To],[Ship-To Party],[Ship-To name],[Country Code of Ship-to],[Country of Ship-to],
        [Material Code],[Material Description],[PH],[Requested Quantity],[Confirmed Quantity],
        [Delivered Quantity],[Invoiced Quantity],[Requested Date (Header)],[Requested Delivery Date (Item)],
        [PGI Date],[Sales Order Created On],[Customer Reference Date],[Delivery Block (Header)],
        [Overall Block],[Allocation Block],[Overall Credit Check],[Item Credit Check],[Billing Block],
        [Status (Header)],[Cancellation Status (Header)],[Rejection Reason],[Ext. Delivery ID],
        [Outbound Delivery],[Shipment Date],[Invoice],[Inv created on date],[Billing Date],
        [Net Value],[Gross Value],[Tax Amount],[Transactional Currency for Net Value],[Unit Price],
        [Plant ID],[SO Item Category],[Plant Name],[Sales order created by],[Incoterms],
        [Incoterms Location],[Payment Terms],[Payment Term Description],[LSP ID],[LSP Name],
        [Vendor],[Tariff Code],[Country of Origin],[Proforma Invoice ID],[Proforma Invoice Date],
        [CCE Status],[Orig. RDD (ZZ_VDATU)],[Color],[Product Division],[Final Destination Country],
        [Pricing Unit (PC)],[Product Unit],[Shipping Condition],[Shipping Mode],[MDS Item Category],
        [MDS status],[Customer Material],[Month],[CYWEEK],[Internal Name],[Prepayment Block2],
        [Overall Block2],[Item Level Delivery Block2],[Sold to Country],[LSU],[Ship to Country],
        [Delivery Center],[Confirmed-Delivered],[> 7 Days],[Delivery Block (Header) 2],[Block status],
        [Invoice status],[Delivery Status],[PO Seeker],[Purchase Order ID],[Purchase Order Item],
        [Ordered Quantity],[ODM Delivered Quantity],[ODM Invoiced Quantity],[Supplier],[Supplier Name],
        [PO Availability],[SW readiness status],[PO Creation Date],[Fulfillment Method],[Charger],
        [Factory],[Priority],[Delivery Week],[LO],[SP/FP Mainboards],[Final Product Division],
        [Factory(CSP)],[Vendor allocation Check],[Duplicate order lines seeker],[Status],[Missing Invoice check]";

    private static string Sanitise(string raw)
    {
        var parts = raw.Trim().Split('.');
        return parts.Length == 2
            ? $"[{parts[0].Trim('[', ']')}].[{parts[1].Trim('[', ']')}]"
            : $"[dbo].[{parts[0].Trim('[', ']')}]";
    }
}
