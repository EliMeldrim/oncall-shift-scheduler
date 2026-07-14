namespace OnCallScheduler.Api.Models;

public class StaffMember
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    /// <summary>Display color as a hex string, e.g. "#4f8ef7".</summary>
    public string Color { get; set; } = "#4f8ef7";
    /// <summary>Maximum consecutive on-call days allowed.</summary>
    public int MaxConsecutiveDays { get; set; } = 3;
    /// <summary>Minimum rest days required between on-call blocks.</summary>
    public int MinRestDays { get; set; } = 1;

    public List<UnavailableRange> UnavailableRanges { get; set; } = new();
}
