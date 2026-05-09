using HMD_Cashflow.Data;
using HMD_Cashflow.Models;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Services;

public class ConfigService(AppDbContext db)
{
    public async Task<AppConfig> GetAsync()
    {
        var cfg = await db.AppConfigs.FirstOrDefaultAsync();
        if (cfg == null)
        {
            cfg = new AppConfig();
            db.AppConfigs.Add(cfg);
            await db.SaveChangesAsync();
        }
        return cfg;
    }

    public async Task SaveAsync(AppConfig cfg)
    {
        cfg.UpdatedAt = DateTime.UtcNow;
        db.AppConfigs.Update(cfg);
        await db.SaveChangesAsync();
    }
}
