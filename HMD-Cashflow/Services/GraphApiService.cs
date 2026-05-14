using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models.ODataErrors;

namespace HMD_Cashflow.Services;

// Credentials are read from IConfiguration: AzureAd__TenantId, AzureAd__ClientId, AzureAd__ClientSecret
// Application permissions required: Files.Read.All, Sites.Read.All (admin-consented)
public class GraphApiService(IConfiguration config)
{
    private GraphServiceClient BuildClient()
    {
        var tenantId     = config["AzureAd:TenantId"]     ?? throw new InvalidOperationException("AzureAd:TenantId is not configured.");
        var clientId     = config["AzureAd:ClientId"]     ?? throw new InvalidOperationException("AzureAd:ClientId is not configured.");
        var clientSecret = config["AzureAd:ClientSecret"] ?? throw new InvalidOperationException("AzureAd:ClientSecret is not configured.");

        var credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
        return new GraphServiceClient(credential);
    }

    // siteUrl  e.g. "https://mobileintra.sharepoint.com/teams/ordermanagement"
    // filePath e.g. "/Reports/Global OB/file.xlsb"                          (exact)
    //          or  "/Reports/Global OB/S4HANA Global OB *.xlsb"            (wildcard → latest match)
    public async Task<Stream> DownloadFileAsync(
        string siteUrl, string filePath,
        IProgress<string>? progress = null)
    {
        var (stream, _) = await DownloadFileWithNameAsync(siteUrl, filePath, progress);
        return stream;
    }

    // Same as DownloadFileAsync but also returns the resolved filename.
    public async Task<(Stream Stream, string ResolvedFileName)> DownloadFileWithNameAsync(
        string siteUrl, string filePath,
        IProgress<string>? progress = null)
    {
        var client = BuildClient();

        progress?.Report($"Connecting to SharePoint: {siteUrl}");

        var site = await ResolveSiteAsync(client, siteUrl);
        progress?.Report($"Site found: {site.DisplayName}. Locating file…");

        var drive = await client.Sites[site.Id].Drive.GetAsync()
            ?? throw new InvalidOperationException("Could not retrieve the default drive for the site.");

        var driveItem = await ResolveDriveItemAsync(client, drive.Id!, filePath, progress);

        progress?.Report($"File: {driveItem.Name} ({driveItem.Size:N0} bytes). Downloading…");

        var stream = await client.Drives[drive.Id].Items[driveItem.Id].Content.GetAsync()
            ?? throw new InvalidOperationException("SharePoint returned empty content for the file.");

        progress?.Report("Download complete.");
        return (stream, driveItem.Name ?? "");
    }

    public async Task<(bool Success, string Message)> TestConnectionAsync(string siteUrl, string filePath)
    {
        var client = BuildClient();

        // Step 1 — resolve site
        Microsoft.Graph.Models.Site? site;
        try
        {
            site = await ResolveSiteAsync(client, siteUrl);
        }
        catch (Exception e)
        {
            return (false, $"Step 1 (site lookup) failed: {Unwrap(e)}");
        }

        // Step 2 — get default drive
        Microsoft.Graph.Models.Drive? drive;
        try
        {
            drive = await client.Sites[site.Id].Drive.GetAsync();
            if (drive is null) return (false, "Step 2 (get drive): drive is null.");
        }
        catch (Exception e)
        {
            return (false, $"Step 2 (get drive) failed: {Unwrap(e)}");
        }

        // Step 3 — resolve file (handles exact + wildcard)
        try
        {
            var driveItem = await ResolveDriveItemAsync(client, drive.Id!, filePath, null);
            var isWildcard = filePath.Contains('*');
            var label = isWildcard ? "Latest file" : "File";
            return (true, $"Connected. {label}: {driveItem.Name} ({driveItem.Size:N0} bytes, modified {driveItem.LastModifiedDateTime:yyyy-MM-dd HH:mm} UTC)");
        }
        catch (Exception e)
        {
            return (false, $"Step 3 (find file) failed: {Unwrap(e)}");
        }
    }

    // Core resolver. Handles exact filename and wildcard (latest-modified) modes.
    private static async Task<Microsoft.Graph.Models.DriveItem> ResolveDriveItemAsync(
        GraphServiceClient client, string driveId, string filePath, IProgress<string>? progress)
    {
        var normalized = filePath.TrimStart('/');

        // Exact mode — fast path, no folder listing
        if (!normalized.Contains('*'))
        {
            var itemKey = $"root:/{normalized}:";
            var item    = await client.Drives[driveId].Items[itemKey].GetAsync()
                ?? throw new FileNotFoundException($"File not found on SharePoint: {filePath}");
            return item;
        }

        // Wildcard mode — split into folder + filename pattern, list, filter, pick latest
        var lastSlash = normalized.LastIndexOf('/');
        var folder    = lastSlash >= 0 ? normalized[..lastSlash]      : "";
        var pattern   = lastSlash >= 0 ? normalized[(lastSlash + 1)..] : normalized;

        if (!pattern.Contains('*'))
            throw new InvalidOperationException(
                $"Wildcard '*' must be in the filename portion of the path, not the folder. Got: {filePath}");

        var folderKey = string.IsNullOrEmpty(folder) ? "root" : $"root:/{folder}:";
        progress?.Report($"Searching folder /{folder} for files matching '{pattern}'…");

        var children = await client.Drives[driveId].Items[folderKey].Children.GetAsync(rc =>
        {
            rc.QueryParameters.Top     = 200;
            rc.QueryParameters.Orderby = ["lastModifiedDateTime desc"];
        });

        if (children?.Value == null || children.Value.Count == 0)
            throw new FileNotFoundException($"Folder is empty or not found: /{folder}");

        // Convert simple "*" wildcard to a regex (case-insensitive)
        var regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*") + "$";
        var regex = new System.Text.RegularExpressions.Regex(
            regexPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        var match = children.Value
            .Where(item => item.File != null && !string.IsNullOrEmpty(item.Name) && regex.IsMatch(item.Name!))
            .OrderByDescending(item => item.LastModifiedDateTime)
            .FirstOrDefault()
            ?? throw new FileNotFoundException(
                $"No file in /{folder} matches pattern '{pattern}'. {children.Value.Count} item(s) were scanned.");

        progress?.Report($"Resolved latest match: {match.Name} (modified {match.LastModifiedDateTime:yyyy-MM-dd HH:mm} UTC)");
        return match;
    }

    private static async Task<Microsoft.Graph.Models.Site> ResolveSiteAsync(
        GraphServiceClient client, string siteUrl)
    {
        // Normalise: accept both "https://host/path" and "host:/path" forms
        var normalized = siteUrl.Trim();
        if (!normalized.StartsWith("http://") && !normalized.StartsWith("https://"))
            normalized = "https://" + normalized.TrimStart(':').TrimStart('/');

        var uri      = new Uri(normalized);
        var hostname = uri.Host;
        var sitePath = uri.AbsolutePath.Trim('/');   // "teams/ordermanagement"

        // Graph API requires "hostname:/path" with leading slash
        var siteKey = $"{hostname}:/{sitePath}";

        // Use raw request to capture the full error body from Graph
        try
        {
            var site = await client.Sites[siteKey].GetAsync();
            return site ?? throw new InvalidOperationException($"Site null for key '{siteKey}'.");
        }
        catch (ODataError oe)
        {
            throw new InvalidOperationException(
                $"Graph OData [{oe.Error?.Code}]: {oe.Error?.Message} | siteKey='{siteKey}'");
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            // Unwrap all inner exceptions to surface the real message
            var msgs = new List<string> { ex.GetType().Name + ": " + ex.Message };
            var inner = ex.InnerException;
            while (inner != null)
            {
                msgs.Add(inner.GetType().Name + ": " + inner.Message);
                inner = inner.InnerException;
            }
            throw new InvalidOperationException(
                $"siteKey='{siteKey}' | " + string.Join(" → ", msgs));
        }
    }

    private static string Unwrap(Exception ex)
    {
        if (ex is ODataError oe)
            return $"[{oe.Error?.Code}] {oe.Error?.Message}";
        var msg = ex.Message;
        var inner = ex.InnerException;
        while (inner != null) { msg += $" → {inner.Message}"; inner = inner.InnerException; }
        return msg;
    }
}
