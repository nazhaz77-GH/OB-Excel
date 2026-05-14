using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMD_Cashflow.Models;

[Table("OB_FxRates", Schema = "ob")]
public class FxRate
{
    [Key, MaxLength(10)]
    public string Currency { get; set; } = "";

    [Required]
    public decimal RateToUSD { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(100)]
    public string? UpdatedBy { get; set; }
}
