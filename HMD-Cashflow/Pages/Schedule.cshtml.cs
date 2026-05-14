using HMD_Cashflow.Data;
using HMD_Cashflow.Models;
using HMD_Cashflow.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HMD_Cashflow.Pages;

public class ScheduleModel(AppDbContext db, ConfigService configSvc) : PageModel
{
    public const int MaxSlots = 5;

    [BindProperty]
    public List<ScheduleSlotInput> Slots { get; set; } = [];

    [BindProperty]
    public bool ScheduleEnabled { get; set; } = true;

    public List<ScheduleSlot> ExistingSlots { get; set; } = [];

    public async Task OnGetAsync()
    {
        var cfg = await configSvc.GetAsync();
        ScheduleEnabled = cfg.ScheduleEnabled;

        ExistingSlots = await db.ScheduleSlots.OrderBy(s => s.TimeUtc).ToListAsync();

        // Build the form with up to MaxSlots rows — pad with empty entries.
        Slots = ExistingSlots
            .Select(s => new ScheduleSlotInput
            {
                Id        = s.Id,
                TimeText  = s.TimeUtc.ToString(@"hh\:mm"),
                Label     = s.Label,
                IsEnabled = s.IsEnabled
            })
            .ToList();

        // Pad empty rows up to MaxSlots — leave them unchecked so the UI matches "blank = unused"
        while (Slots.Count < MaxSlots)
            Slots.Add(new ScheduleSlotInput { IsEnabled = false });
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        ExistingSlots = await db.ScheduleSlots.ToListAsync();
        var byId      = ExistingSlots.ToDictionary(s => s.Id);
        var nowUtc    = DateTime.UtcNow;
        var user      = User.Identity?.Name;

        // Persist master switch
        var cfg = await db.AppConfigs.FirstOrDefaultAsync();
        if (cfg != null)
        {
            cfg.ScheduleEnabled = ScheduleEnabled;
            cfg.UpdatedAt       = nowUtc;
        }

        var keptIds = new HashSet<int>();

        foreach (var input in Slots.Take(MaxSlots))
        {
            // Empty time → row treated as deleted/unused
            if (string.IsNullOrWhiteSpace(input.TimeText))
                continue;

            if (!TimeSpan.TryParse(input.TimeText, out var time))
            {
                TempData["Error"] = $"Invalid time '{input.TimeText}'. Use HH:MM (e.g. 08:00).";
                return RedirectToPage();
            }
            // Round/clamp to whole minute precision
            time = new TimeSpan(time.Hours, time.Minutes, 0);

            if (input.Id > 0 && byId.TryGetValue(input.Id, out var existing))
            {
                existing.TimeUtc   = time;
                existing.Label     = input.Label;
                existing.IsEnabled = input.IsEnabled;
                existing.UpdatedAt = nowUtc;
                existing.UpdatedBy = user;
                keptIds.Add(existing.Id);
            }
            else
            {
                var fresh = new ScheduleSlot
                {
                    TimeUtc   = time,
                    Label     = input.Label,
                    IsEnabled = input.IsEnabled,
                    CreatedAt = nowUtc,
                    UpdatedAt = nowUtc,
                    UpdatedBy = user
                };
                db.ScheduleSlots.Add(fresh);
            }
        }

        // Delete any existing slot that the user cleared out of the form
        foreach (var existing in ExistingSlots.Where(s => !keptIds.Contains(s.Id)))
            db.ScheduleSlots.Remove(existing);

        await db.SaveChangesAsync();
        TempData["Message"] = "Schedule saved.";
        return RedirectToPage();
    }
}

public class ScheduleSlotInput
{
    public int     Id        { get; set; }
    public string? TimeText  { get; set; }       // "HH:MM" — empty means delete/unused
    public string? Label     { get; set; }
    public bool    IsEnabled { get; set; } = true;
}
