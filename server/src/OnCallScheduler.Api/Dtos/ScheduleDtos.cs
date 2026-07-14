using System.ComponentModel.DataAnnotations;

namespace OnCallScheduler.Api.Dtos;

public record GenerateScheduleRequest(
    [Required] [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Month must be in YYYY-MM format.")]
    string Month,
    [Range(0.1, 10.0)] double? WeekendWeight);

public record OverrideRequest(int? StaffId);

public record ExclusionReasonDto(int StaffId, string StaffName, string Reason);

public record ConflictDto(string Date, List<ExclusionReasonDto> Reasons);

public record ScheduleDayDto(
    string Date,
    int? StaffId,
    bool IsOverride,
    bool IsWeekend,
    List<string> Warnings);

public record ScheduleResponse(
    string Month,
    bool Generated,
    double WeekendWeight,
    List<ScheduleDayDto> Days,
    List<ConflictDto> Conflicts);

public record OverrideResponse(ScheduleDayDto Day, List<string> Warnings);

public record PersonStatsDto(
    int StaffId,
    string Name,
    string Color,
    int TotalDays,
    int WeekdayDays,
    int WeekendDays,
    double WeightedTotal);

public record FairnessStatsResponse(
    string Month,
    double WeekendWeight,
    List<PersonStatsDto> PerPerson,
    double Variance);
