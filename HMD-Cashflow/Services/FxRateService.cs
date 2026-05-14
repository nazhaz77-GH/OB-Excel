using HMD_Cashflow.Data;
using HMD_Cashflow.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace HMD_Cashflow.Services;

public class FxRateService(AppDbContext db)
{
    // Returns all saved rates as currency -> RateToUSD
    public async Task<Dictionary<string, decimal>> GetRatesAsync()
    {
        var rates = await db.FxRates.ToListAsync();
        return rates.ToDictionary(r => r.Currency, r => r.RateToUSD, StringComparer.OrdinalIgnoreCase);
    }

    // Save or update a set of rates
    public async Task UpsertRatesAsync(Dictionary<string, decimal> rates, string? updatedBy = null)
    {
        var now = DateTime.UtcNow;
        foreach (var (currency, rate) in rates)
        {
            var existing = await db.FxRates.FindAsync(currency.ToUpperInvariant());
            if (existing is null)
            {
                db.FxRates.Add(new FxRate
                {
                    Currency  = currency.ToUpperInvariant(),
                    RateToUSD = rate,
                    UpdatedAt = now,
                    UpdatedBy = updatedBy
                });
            }
            else
            {
                existing.RateToUSD = rate;
                existing.UpdatedAt = now;
                existing.UpdatedBy = updatedBy;
            }
        }
        await db.SaveChangesAsync();
    }

    // Fetch latest rates from open.er-api.com (base USD).
    // Returns currency -> RateToUSD (inverted: 1 foreign = 1/x USD).
    // Does NOT save to DB — caller decides whether to persist.
    public async Task<(bool Success, string Error, Dictionary<string, decimal> Rates)> FetchFromApiAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var json = await http.GetStringAsync("https://open.er-api.com/v6/latest/USD");

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("result", out var resultProp) || resultProp.GetString() != "success")
                return (false, "API returned non-success result.", []);

            if (!root.TryGetProperty("rates", out var ratesProp))
                return (false, "API response missing 'rates' field.", []);

            // API gives: 1 USD = X foreign. Invert to get: 1 foreign = Y USD.
            var dict = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            dict["USD"] = 1m; // always exact
            foreach (var prop in ratesProp.EnumerateObject())
            {
                if (prop.Value.TryGetDecimal(out var usdPerForeign) && usdPerForeign > 0)
                    dict[prop.Name] = Math.Round(1m / usdPerForeign, 6);
            }

            return (true, "", dict);
        }
        catch (Exception ex)
        {
            return (false, ex.Message, []);
        }
    }

    // Given a set of currency codes from the ETL data, return which ones have no saved rate
    public async Task<List<string>> GetMissingCurrenciesAsync(IEnumerable<string> currencies)
    {
        var upper   = currencies.Select(c => c.ToUpperInvariant()).Distinct().ToList();
        var saved   = await db.FxRates.Where(r => upper.Contains(r.Currency)).Select(r => r.Currency).ToListAsync();
        var savedSet = saved.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return upper.Where(c => !savedSet.Contains(c)).ToList();
    }
}
