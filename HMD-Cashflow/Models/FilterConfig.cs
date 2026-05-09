using System.ComponentModel.DataAnnotations;

namespace HMD_Cashflow.Models;

public class FilterConfig
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; } = "Default";

    // JSON-serialised string[] of column names to include
    public string SelectedColumnsJson { get; set; } = "[]";

    // JSON-serialised RowCondition[]
    public string RowConditionsJson { get; set; } = "[]";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class RowCondition
{
    public string Column { get; set; } = "";
    public string Operator { get; set; } = "Equals";  // Equals, NotEquals, Contains, StartsWith, GreaterThan, LessThan, IsEmpty, IsNotEmpty
    public string Value { get; set; } = "";
    public string Logic { get; set; } = "AND";        // AND / OR (ignored for first condition)
}
