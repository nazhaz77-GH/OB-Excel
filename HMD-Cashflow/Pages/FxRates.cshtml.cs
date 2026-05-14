using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HMD_Cashflow.Pages;

[IgnoreAntiforgeryToken]
public class FxRatesModel(FxRateService fxSvc) : PageModel
{
    public void OnGet() { }

    // GET /FxRates?handler=Rates
    // Returns all saved rates + any currencies present in OB data but missing a rate
    public async Task<IActionResult> OnGetRatesAsync()
    {
        var rates = await fxSvc.GetRatesAsync();
        return new JsonResult(new
        {
            rates = rates.OrderBy(kv => kv.Key)
                         .Select(kv => new { currency = kv.Key, rateToUsd = kv.Value })
                         .ToList()
        });
    }

    // GET /FxRates?handler=FetchApi
    // Fetches latest rates from open.er-api.com — does NOT save, returns preview
    public async Task<IActionResult> OnGetFetchApiAsync()
    {
        var (success, error, rates) = await fxSvc.FetchFromApiAsync();
        if (!success)
            return new JsonResult(new { success = false, error });

        return new JsonResult(new
        {
            success = true,
            rates = rates.OrderBy(kv => kv.Key)
                         .Select(kv => new { currency = kv.Key, rateToUsd = kv.Value })
                         .ToList()
        });
    }

    // POST /FxRates?handler=Save
    // Body: { rates: [{ currency, rateToUsd }, ...] }
    public async Task<IActionResult> OnPostSaveAsync([FromBody] SaveRatesRequest req)
    {
        if (req.Rates is null || req.Rates.Count == 0)
            return new JsonResult(new { success = false, error = "No rates provided." });

        var dict = req.Rates
            .Where(r => !string.IsNullOrWhiteSpace(r.Currency) && r.RateToUsd > 0)
            .ToDictionary(r => r.Currency!.ToUpperInvariant(), r => r.RateToUsd);

        await fxSvc.UpsertRatesAsync(dict, User.Identity?.Name);
        return new JsonResult(new { success = true, saved = dict.Count });
    }
}

public class SaveRatesRequest
{
    public List<RateEntry>? Rates { get; set; }
}

public class RateEntry
{
    public string? Currency  { get; set; }
    public decimal RateToUsd { get; set; }
}
