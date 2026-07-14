using System.Text.Json.Serialization;

namespace OnCallScheduler.Api.Models;

public class ShiftAssignment
{
    public int Id { get; set; }
    /// <summary>Month key in YYYY-MM format.</summary>
    public string Month { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    /// <summary>Null means the day is unassigned.</summary>
    public int? StaffMemberId { get; set; }
    /// <summary>True when the assignment was set manually rather than by the generator.</summary>
    public bool IsOverride { get; set; }

    [JsonIgnore]
    public StaffMember? StaffMember { get; set; }
}
