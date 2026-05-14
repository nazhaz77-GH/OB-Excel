using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMD_Cashflow.Models;

[Table("OB_EtlRunLog", Schema = "ob")]
public class EtlRunLog
{
    [Key]
    public int Id { get; set; }

    public DateTime  StartedAt { get; set; }
    public DateTime? EndedAt   { get; set; }

    [Required, MaxLength(20)]
    public string TriggerType { get; set; } = "Manual";  // 'Manual' | 'Scheduled'

    [MaxLength(200)]
    public string? TriggeredBy { get; set; }

    [Required, MaxLength(20)]
    public string Status { get; set; } = "Running";       // 'Running' | 'Success' | 'Failed'

    public int? RowsLoaded    { get; set; }
    public int? DuplicateRows { get; set; }

    [MaxLength(500)]
    public string? ResolvedFileName { get; set; }

    public int? DurationSeconds { get; set; }

    public string? ErrorMessage { get; set; }
}
