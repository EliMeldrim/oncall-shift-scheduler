using System.Text.Json.Serialization;

namespace OnCallScheduler.Api.Models;

public class UnavailableRange
{
    public int Id { get; set; }
    public int StaffMemberId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }

    [JsonIgnore]
    public StaffMember? StaffMember { get; set; }
}
