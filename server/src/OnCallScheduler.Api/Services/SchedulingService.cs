namespace OnCallScheduler.Api.Services;

/// <summary>
/// Pure, deterministic scheduling engine. No I/O, no persistence — fully unit-testable.
///
/// Algorithm: greedy fair rotation. Days are processed in order; for each day the set of
/// eligible staff is computed (not unavailable, would not exceed max consecutive days,
/// satisfies min rest between blocks). Among eligible staff the one with the lowest
/// weighted total is chosen (weekends count more via <c>weekendWeight</c>), with ties
/// broken by least-recently assigned, then by staff id — making the output deterministic
/// for identical inputs. Days with no eligible staff are left unassigned and reported as
/// conflicts with a per-person exclusion reason.
/// </summary>
public class SchedulingService
{
    public const double DefaultWeekendWeight = 1.5;

    /// <summary>Generates a full month's assignments.</summary>
    public GenerationResult GenerateMonth(
        int year,
        int month,
        IReadOnlyList<StaffConstraints> staff,
        double weekendWeight = DefaultWeekendWeight)
    {
        if (month is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(month));
        if (weekendWeight <= 0) throw new ArgumentOutOfRangeException(nameof(weekendWeight));

        var daysInMonth = DateTime.DaysInMonth(year, month);
        var assignments = new Dictionary<DateOnly, int?>(daysInMonth);
        var conflicts = new List<DayConflict>();
        var state = staff.ToDictionary(s => s.Id, _ => new StaffState());

        // Deterministic iteration order regardless of caller's list order.
        var orderedStaff = staff.OrderBy(s => s.Id).ToList();

        for (var dayNum = 1; dayNum <= daysInMonth; dayNum++)
        {
            var date = new DateOnly(year, month, dayNum);
            var eligible = new List<StaffConstraints>();
            var exclusions = new List<ExclusionReason>();

            foreach (var person in orderedStaff)
            {
                var reason = GetExclusionReason(person, date, state[person.Id]);
                if (reason is null) eligible.Add(person);
                else exclusions.Add(new ExclusionReason(person.Id, person.Name, reason));
            }

            if (eligible.Count == 0)
            {
                assignments[date] = null;
                conflicts.Add(new DayConflict(date, exclusions));
                continue;
            }

            var chosen = eligible
                .OrderBy(p => state[p.Id].WeightedTotal)
                .ThenBy(p => state[p.Id].LastAssigned ?? DateOnly.MinValue)
                .ThenBy(p => p.Id)
                .First();

            assignments[date] = chosen.Id;

            var st = state[chosen.Id];
            st.CurrentRunLength = st.LastAssigned == date.AddDays(-1) ? st.CurrentRunLength + 1 : 1;
            st.LastAssigned = date;
            st.WeightedTotal += DayWeight(date, weekendWeight);
        }

        return new GenerationResult(assignments, conflicts);
    }

    /// <summary>
    /// Validates assigning <paramref name="person"/> on <paramref name="date"/> against an
    /// existing month of assignments (used for manual overrides and conflict re-checks).
    /// Returns a list of human-readable constraint violations; empty list = no violations.
    /// </summary>
    public IReadOnlyList<string> ValidateAssignment(
        DateOnly date,
        StaffConstraints person,
        IReadOnlyDictionary<DateOnly, int?> monthAssignments)
    {
        var warnings = new List<string>();

        foreach (var range in person.UnavailableRanges)
        {
            if (range.Contains(date))
            {
                warnings.Add($"{person.Name} is unavailable {range.Start:yyyy-MM-dd} to {range.End:yyyy-MM-dd}.");
                break;
            }
        }

        // Set of days this person would hold, including the hypothetical one.
        var held = monthAssignments
            .Where(kv => kv.Value == person.Id && kv.Key != date)
            .Select(kv => kv.Key)
            .Append(date)
            .OrderBy(d => d)
            .ToList();

        // Find the contiguous run containing `date`.
        var runStart = date;
        while (held.Contains(runStart.AddDays(-1))) runStart = runStart.AddDays(-1);
        var runEnd = date;
        while (held.Contains(runEnd.AddDays(1))) runEnd = runEnd.AddDays(1);
        var runLength = runEnd.DayNumber - runStart.DayNumber + 1;

        if (runLength > person.MaxConsecutiveDays)
            warnings.Add($"{person.Name} would be on call {runLength} consecutive days (max {person.MaxConsecutiveDays}).");

        // Rest gap to the previous block (nearest held day before the run).
        var prev = held.Where(d => d < runStart).Cast<DateOnly?>().LastOrDefault();
        if (prev is { } p)
        {
            var gap = runStart.DayNumber - p.DayNumber - 1;
            if (gap < person.MinRestDays)
                warnings.Add($"Only {gap} rest day(s) before this block for {person.Name} (min {person.MinRestDays}).");
        }

        // Rest gap to the next block (nearest held day after the run).
        var next = held.Where(d => d > runEnd).Cast<DateOnly?>().FirstOrDefault();
        if (next is { } n)
        {
            var gap = n.DayNumber - runEnd.DayNumber - 1;
            if (gap < person.MinRestDays)
                warnings.Add($"Only {gap} rest day(s) after this block for {person.Name} (min {person.MinRestDays}).");
        }

        return warnings;
    }

    public static bool IsWeekend(DateOnly date) =>
        date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    public static double DayWeight(DateOnly date, double weekendWeight) =>
        IsWeekend(date) ? weekendWeight : 1.0;

    /// <summary>Population variance of a sequence (0 when fewer than 2 values).</summary>
    public static double Variance(IReadOnlyCollection<double> values)
    {
        if (values.Count < 2) return 0;
        var mean = values.Average();
        return values.Sum(v => (v - mean) * (v - mean)) / values.Count;
    }

    private string? GetExclusionReason(StaffConstraints person, DateOnly date, StaffState st)
    {
        if (person.UnavailableRanges.Any(r => r.Contains(date)))
            return "Unavailable on this date";

        var yesterday = date.AddDays(-1);

        if (st.LastAssigned == yesterday && st.CurrentRunLength >= person.MaxConsecutiveDays)
            return $"Would exceed max consecutive days ({person.MaxConsecutiveDays})";

        if (st.LastAssigned is { } last && last != yesterday)
        {
            var restDays = date.DayNumber - last.DayNumber - 1;
            if (restDays < person.MinRestDays)
                return $"Needs {person.MinRestDays} rest day(s) after last block (has {restDays})";
        }

        return null;
    }

    private sealed class StaffState
    {
        public double WeightedTotal;
        public DateOnly? LastAssigned;
        public int CurrentRunLength;
    }
}
