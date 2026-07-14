namespace OnCallScheduler.Api.Services;

/// <summary>An inclusive date range.</summary>
public readonly record struct DateRange(DateOnly Start, DateOnly End)
{
    public bool Contains(DateOnly date) => date >= Start && date <= End;
}

/// <summary>Constraint snapshot of a staff member, decoupled from persistence.</summary>
public sealed record StaffConstraints(
    int Id,
    string Name,
    int MaxConsecutiveDays,
    int MinRestDays,
    IReadOnlyList<DateRange> UnavailableRanges);

/// <summary>Why a specific person could not take a specific day.</summary>
public sealed record ExclusionReason(int StaffId, string StaffName, string Reason);

/// <summary>A day for which no staff member was eligible.</summary>
public sealed record DayConflict(DateOnly Date, IReadOnlyList<ExclusionReason> Reasons);

/// <summary>Result of generating a month: date -> staff id (null = unassigned) plus conflicts.</summary>
public sealed record GenerationResult(
    IReadOnlyDictionary<DateOnly, int?> Assignments,
    IReadOnlyList<DayConflict> Conflicts);
