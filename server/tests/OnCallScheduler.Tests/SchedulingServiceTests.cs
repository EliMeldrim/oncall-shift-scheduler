using OnCallScheduler.Api.Services;
using Xunit;

namespace OnCallScheduler.Tests;

public class SchedulingServiceTests
{
    private readonly SchedulingService _sut = new();

    private static StaffConstraints Staff(
        int id,
        string? name = null,
        int maxConsecutive = 3,
        int minRest = 1,
        params DateRange[] unavailable) =>
        new(id, name ?? $"Person {id}", maxConsecutive, minRest, unavailable);

    // ---------------------------------------------------------------
    // Constraint exclusions
    // ---------------------------------------------------------------

    [Fact]
    public void UnavailableStaff_IsNeverAssignedInsideTheRange()
    {
        var vacation = new DateRange(new DateOnly(2026, 1, 5), new DateOnly(2026, 1, 15));
        var staff = new[]
        {
            Staff(1, unavailable: vacation),
            Staff(2),
            Staff(3),
        };

        var result = _sut.GenerateMonth(2026, 1, staff);

        foreach (var (date, staffId) in result.Assignments)
        {
            if (vacation.Contains(date))
                Assert.NotEqual(1, staffId);
        }
    }

    [Fact]
    public void MinRestDays_AreRespectedBetweenBlocks()
    {
        var staff = new[]
        {
            Staff(1, minRest: 3),
            Staff(2, minRest: 3),
            Staff(3, minRest: 3),
        };

        var result = _sut.GenerateMonth(2026, 1, staff);

        foreach (var person in staff)
        {
            var days = result.Assignments
                .Where(kv => kv.Value == person.Id)
                .Select(kv => kv.Key)
                .OrderBy(d => d)
                .ToList();

            for (var i = 1; i < days.Count; i++)
            {
                var gap = days[i].DayNumber - days[i - 1].DayNumber - 1;
                // Either same block (gap == -0 means consecutive) or full rest observed.
                Assert.True(gap == 0 || gap >= person.MinRestDays,
                    $"Person {person.Id} had a {gap}-day gap between {days[i - 1]} and {days[i]}");
            }
        }
    }

    // ---------------------------------------------------------------
    // Max consecutive enforcement
    // ---------------------------------------------------------------

    [Fact]
    public void NoOne_ExceedsMaxConsecutiveDays()
    {
        var staff = new[]
        {
            Staff(1, maxConsecutive: 2),
            Staff(2, maxConsecutive: 2),
        };

        var result = _sut.GenerateMonth(2026, 3, staff);

        foreach (var person in staff)
        {
            var run = 0;
            DateOnly? prev = null;
            foreach (var date in result.Assignments
                         .Where(kv => kv.Value == person.Id)
                         .Select(kv => kv.Key)
                         .OrderBy(d => d))
            {
                run = prev == date.AddDays(-1) ? run + 1 : 1;
                Assert.True(run <= person.MaxConsecutiveDays,
                    $"Person {person.Id} was on call {run} consecutive days at {date}");
                prev = date;
            }
        }
    }

    [Fact]
    public void SinglePerson_HitsMaxConsecutive_ThenConflicts_ThenResumesAfterRest()
    {
        var staff = new[] { Staff(1, maxConsecutive: 3, minRest: 1) };

        var result = _sut.GenerateMonth(2026, 1, staff);

        // Days 1-3 assigned, day 4 must be a conflict (max consecutive), day 5 resumes.
        Assert.Equal(1, result.Assignments[new DateOnly(2026, 1, 1)]);
        Assert.Equal(1, result.Assignments[new DateOnly(2026, 1, 2)]);
        Assert.Equal(1, result.Assignments[new DateOnly(2026, 1, 3)]);
        Assert.Null(result.Assignments[new DateOnly(2026, 1, 4)]);
        Assert.Equal(1, result.Assignments[new DateOnly(2026, 1, 5)]);

        var conflict = Assert.Single(result.Conflicts, c => c.Date == new DateOnly(2026, 1, 4));
        var reason = Assert.Single(conflict.Reasons);
        Assert.Equal(1, reason.StaffId);
        Assert.Contains("max consecutive", reason.Reason, StringComparison.OrdinalIgnoreCase);
    }

    // ---------------------------------------------------------------
    // Fairness distribution
    // ---------------------------------------------------------------

    [Fact]
    public void UnconstrainedStaff_ReceiveNearlyEqualTotals()
    {
        var staff = Enumerable.Range(1, 4).Select(i => Staff(i)).ToArray();

        var result = _sut.GenerateMonth(2026, 1, staff); // 31 days

        Assert.Empty(result.Conflicts);

        var totals = staff
            .Select(s => result.Assignments.Count(kv => kv.Value == s.Id))
            .ToList();

        Assert.Equal(31, totals.Sum());
        Assert.True(totals.Max() - totals.Min() <= 1,
            $"Totals not balanced: [{string.Join(", ", totals)}]");
    }

    [Fact]
    public void WeekendWeighting_KeepsWeightedTotalsBalanced()
    {
        const double weight = 2.0;
        var staff = Enumerable.Range(1, 3).Select(i => Staff(i)).ToArray();

        var result = _sut.GenerateMonth(2026, 5, staff, weight);

        var weighted = staff.Select(s => result.Assignments
                .Where(kv => kv.Value == s.Id)
                .Sum(kv => SchedulingService.DayWeight(kv.Key, weight)))
            .ToList();

        // Weighted totals should be tightly clustered (within one weekend shift).
        Assert.True(weighted.Max() - weighted.Min() <= weight,
            $"Weighted totals not balanced: [{string.Join(", ", weighted)}]");
    }

    // ---------------------------------------------------------------
    // No-eligible-person conflict
    // ---------------------------------------------------------------

    [Fact]
    public void DayWithNoEligibleStaff_IsUnassigned_AndReportsAReasonPerPerson()
    {
        var blackout = new DateRange(new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 10));
        var staff = new[]
        {
            Staff(1, unavailable: blackout),
            Staff(2, unavailable: blackout),
            Staff(3, unavailable: blackout),
        };

        var result = _sut.GenerateMonth(2026, 1, staff);

        Assert.Null(result.Assignments[new DateOnly(2026, 1, 10)]);

        var conflict = Assert.Single(result.Conflicts, c => c.Date == new DateOnly(2026, 1, 10));
        Assert.Equal(3, conflict.Reasons.Count);
        Assert.All(conflict.Reasons, r => Assert.Contains("Unavailable", r.Reason));
        Assert.Equal(new[] { 1, 2, 3 }, conflict.Reasons.Select(r => r.StaffId).OrderBy(x => x));
    }

    // ---------------------------------------------------------------
    // Determinism
    // ---------------------------------------------------------------

    [Fact]
    public void SameInputs_ProduceIdenticalSchedules()
    {
        var staff = new[]
        {
            Staff(3, maxConsecutive: 2, minRest: 2),
            Staff(1, unavailable: new DateRange(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 7))),
            Staff(2),
        };

        var first = _sut.GenerateMonth(2026, 4, staff);
        var second = _sut.GenerateMonth(2026, 4, staff.Reverse().ToArray()); // order must not matter

        Assert.Equal(
            first.Assignments.OrderBy(kv => kv.Key),
            second.Assignments.OrderBy(kv => kv.Key));
    }

    // ---------------------------------------------------------------
    // Override validation
    // ---------------------------------------------------------------

    [Fact]
    public void ValidateAssignment_FlagsUnavailability()
    {
        var person = Staff(1, unavailable: new DateRange(new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 12)));
        var empty = new Dictionary<DateOnly, int?>();

        var warnings = _sut.ValidateAssignment(new DateOnly(2026, 1, 11), person, empty);

        var warning = Assert.Single(warnings);
        Assert.Contains("unavailable", warning, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidateAssignment_FlagsConsecutiveRunAndRestViolations()
    {
        var person = Staff(1, maxConsecutive: 2, minRest: 2);
        var assignments = new Dictionary<DateOnly, int?>
        {
            [new DateOnly(2026, 1, 5)] = 1,
            [new DateOnly(2026, 1, 6)] = 1,
            [new DateOnly(2026, 1, 9)] = 1,
        };

        // Extending the 5-6 block to 3 days AND leaving only 2 rest days before the 9th...
        // gap 8-8 (1 day) < minRest 2 => both warnings fire.
        var warnings = _sut.ValidateAssignment(new DateOnly(2026, 1, 7), person, assignments);

        Assert.Contains(warnings, w => w.Contains("consecutive", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(warnings, w => w.Contains("rest", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ValidateAssignment_ReturnsEmpty_WhenNoConstraintIsViolated()
    {
        var person = Staff(1);
        var assignments = new Dictionary<DateOnly, int?>
        {
            [new DateOnly(2026, 1, 5)] = 1,
        };

        var warnings = _sut.ValidateAssignment(new DateOnly(2026, 1, 8), person, assignments);

        Assert.Empty(warnings);
    }
}
