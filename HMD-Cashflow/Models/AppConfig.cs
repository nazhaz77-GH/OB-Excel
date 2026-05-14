using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMD_Cashflow.Models;

[Table("OB_AppConfig", Schema = "ob")]
public class AppConfig
{
    [Key]
    public int Id { get; set; }

    // "Local" or "SharePoint"
    [Required, MaxLength(20)]
    public string FileSource { get; set; } = "Local";

    [MaxLength(500)]
    public string? LocalFilePath { get; set; }

    [MaxLength(500)]
    public string? SharePointSiteUrl { get; set; }

    [MaxLength(500)]
    public string? SharePointFilePath { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Master switch for the background ETL scheduler. When false, all slots are paused regardless of their individual IsEnabled state.
    public bool ScheduleEnabled { get; set; } = true;

    // Last successful upload metadata — surfaced on /FileSource and via /api/orderbook/status
    [MaxLength(255)]
    public string? LastUploadedFileName { get; set; }

    public DateTime? LastUploadedAt { get; set; }

    [MaxLength(200)]
    public string? LastUploadedBy { get; set; }
}
