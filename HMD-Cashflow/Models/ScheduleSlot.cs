using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMD_Cashflow.Models;

[Table("OB_ScheduleSlot", Schema = "ob")]
public class ScheduleSlot
{
    [Key]
    public int Id { get; set; }

    // Time-of-day in UTC at which this slot fires
    public TimeSpan TimeUtc { get; set; }

    [MaxLength(50)]
    public string? Label { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime? LastRunAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(200)]
    public string? UpdatedBy { get; set; }
}
