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
}
