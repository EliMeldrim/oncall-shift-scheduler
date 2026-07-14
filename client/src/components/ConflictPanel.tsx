import type { Conflict } from "../types";

interface Props {
  conflicts: Conflict[];
  onSelectDate: (date: string) => void;
}

export default function ConflictPanel({ conflicts, onSelectDate }: Props) {
  return (
    <div className="card conflicts" style={{ marginBottom: 16 }}>
      <h2>
        {conflicts.length} day{conflicts.length > 1 ? "s" : ""} could not be assigned
      </h2>
      <ul>
        {conflicts.map((c) => (
          <li key={c.date}>
            <button className="danger-ghost" onClick={() => onSelectDate(c.date)}>
              {c.date}
            </button>{" "}
            — no eligible staff:
            {c.reasons.map((r) => (
              <span className="reason" key={r.staffId}>
                {r.staffName}: {r.reason}
              </span>
            ))}
          </li>
        ))}
      </ul>
      <p className="muted">
        Click a date to resolve it with a manual override, or loosen constraints and regenerate.
      </p>
    </div>
  );
}
