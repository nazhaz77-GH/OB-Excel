using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HMD_Cashflow.Models;

[Table("OB_FieldMapping", Schema = "ob")]
public class FieldMapping
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string SqlColumnName { get; set; } = "";

    [Required, MaxLength(100)]
    public string ExcelColumnName { get; set; } = "";

    // 1 = first occurrence, 2 = second occurrence (for duplicate header pairs)
    public int OccurrenceIndex { get; set; } = 1;

    // Only Seeker is required; all other columns are optional
    public bool IsRequired { get; set; } = false;
}
