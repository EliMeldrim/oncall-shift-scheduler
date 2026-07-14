using System.ComponentModel.DataAnnotations;

namespace OnCallScheduler.Api.Dtos;

public record StaffUpsertRequest(
    [Required] [MaxLength(100)] string Name,
    [MaxLength(100)] string? Role,
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Color must be a hex string like #4f8ef7.")]
    string? Color,
    [Range(1, 31)] int? MaxConsecutiveDays,
    [Range(0, 31)] int? MinRestDays);

public record UnavailableRangeRequest(
    [Required] DateOnly StartDate,
    [Required] DateOnly EndDate,
    [MaxLength(200)] string? Reason);
