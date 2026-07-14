namespace OnCallScheduler.Api.Models;

/// <summary>Metadata for a generated month (one row per month).</summary>
public class MonthSchedule
{
    /// <summary>Month key in YYYY-MM format (primary key).</summary>
    public string Month { get; set; } = string.Empty;
    /// <summary>Fairness weight applied to weekend days when this month was generated.</summary>
    public double WeekendWeight { get; set; } = 1.5;
    public DateTime GeneratedAtUtc { get; set; }
}
