import { useMemo } from "react";
import type { Schedule, ScheduleDay, StaffMember } from "../types";

interface Props {
  month: string; // YYYY-MM
  schedule: Schedule | null;
  staffById: Map<number, StaffMember>;
  onSelectDate: (date: string) => void;
}

const WEEKDAYS = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

/** Builds the calendar as an array of weeks; null = padding cell outside the month. */
function buildWeeks(month: string): (string | null)[][] {
  const [y, m] = month.split("-").map(Number);
  const daysInMonth = new Date(y, m, 0).getDate();
  const firstWeekday = new Date(y, m - 1, 1).getDay(); // 0 = Sunday

  const cells: (string | null)[] = Array(firstWeekday).fill(null);
  for (let d = 1; d <= daysInMonth; d++) {
    cells.push(`${month}-${String(d).padStart(2, "0")}`);
  }
  while (cells.length % 7 !== 0) cells.push(null);

  const weeks: (string | null)[][] = [];
  for (let i = 0; i < cells.length; i += 7) weeks.push(cells.slice(i, i + 7));
  return weeks;
}

export default function CalendarGrid({ month, schedule, staffById, onSelectDate }: Props) {
  const weeks = useMemo(() => buildWeeks(month), [month]);

  const dayByDate = useMemo(() => {
    const map = new Map<string, ScheduleDay>();
    schedule?.days.forEach((d) => map.set(d.date, d));
    return map;
  }, [schedule]);

  const conflictDates = useMemo(
    () => new Set(schedule?.conflicts.map((c) => c.date) ?? []),
    [schedule]
  );

  const generated = schedule?.generated ?? false;

  return (
    <div className="card calendar">
      <div className="calendar-head">
        {WEEKDAYS.map((w) => (
          <div key={w}>{w}</div>
        ))}
      </div>
      {weeks.map((week, wi) => (
        <div className="calendar-week" key={wi}>
          {week.map((date, di) => {
            if (!date) return <div className="day-cell empty" key={di} />;

            const day = dayByDate.get(date);
            const person = day?.staffId != null ? staffById.get(day.staffId) : undefined;
            const isConflict = conflictDates.has(date);
            const dow = new Date(date + "T00:00:00").getDay();
            const isWeekend = dow === 0 || dow === 6;
            const dayNum = Number(date.slice(-2));

            return (
              <button
                key={date}
                className={`day-cell${isWeekend ? " weekend" : ""}${isConflict ? " conflict" : ""}`}
                onClick={() => onSelectDate(date)}
                title="Click to override this day"
              >
                <span className="day-num">
                  {dayNum}
                  <span className="badges">
                    {day?.isOverride && <span className="badge override">manual</span>}
                    {day && day.warnings.length > 0 && <span className="badge warn">!</span>}
                    {isConflict && <span className="badge conflict-badge">conflict</span>}
                  </span>
                </span>
                {person ? (
                  <span className="chip" style={{ background: person.color }}>
                    <span className="dot" />
                    <span className="chip-name">{person.name}</span>
                  </span>
                ) : day ? (
                  <span className="unassigned-label">Unassigned</span>
                ) : generated ? null : (
                  <span className="unassigned-label">—</span>
                )}
              </button>
            );
          })}
        </div>
      ))}
      {!generated && (
        <p className="muted" style={{ margin: "8px 4px 0" }}>
          No schedule generated for this month yet. Add staff, then click <strong>Generate schedule</strong>.
          You can also click any day to assign someone manually.
        </p>
      )}
    </div>
  );
}
