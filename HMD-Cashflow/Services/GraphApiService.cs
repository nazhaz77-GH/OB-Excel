namespace HMD_Cashflow.Services;

// Full implementation will be added once Application permissions are confirmed
// by IT on the HMD-Cashflow App Registration.
// Credentials are read from IConfiguration SharePoint:TenantId/ClientId/ClientSecret
// — never stored in the database or shown in the UI.
public class GraphApiService(IConfiguration config)
{
    public Task<Stream> DownloadFileAsync(
        string siteUrl, string filePath,
        IProgress<string>? progress = null)
    {
        var tenantId     = config["SharePoint:TenantId"]     ?? throw new InvalidOperationException("SharePoint:TenantId is not configured.");
        var clientId     = config["SharePoint:ClientId"]     ?? throw new InvalidOperationException("SharePoint:ClientId is not configured.");
        var clientSecret = config["SharePoint:ClientSecret"] ?? throw new InvalidOperationException("SharePoint:ClientSecret is not configured.");

        // TODO: implement once IT confirms Application permissions are in place
        throw new NotImplementedException(
            "SharePoint integration will be implemented once IT confirms Application permissions on the App Registration.");
    }

    public Task<(bool Success, string Message)> TestConnectionAsync(string siteUrl, string filePath)
    {
        try
        {
            var tenantId     = config["SharePoint:TenantId"];
            var clientId     = config["SharePoint:ClientId"];
            var clientSecret = config["SharePoint:ClientSecret"];

            if (string.IsNullOrWhiteSpace(tenantId) || string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
                return Task.FromResult((false, "SharePoint credentials are not configured. Add SharePoint:TenantId, ClientId and ClientSecret to app settings."));

            return Task.FromResult((false, "SharePoint integration is not yet active. Pending IT confirmation of Application permissions."));
        }
        catch (Exception ex)
        {
            return Task.FromResult((false, $"Connection failed: {ex.Message}"));
        }
    }
}
