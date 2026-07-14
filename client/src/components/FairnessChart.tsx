import type { FairnessStats } from "../types";

interface Props {
  stats: FairnessStats | null;
}

export default function FairnessChart({ stats }: Props) {
  const rows = stats?.perPerson ?? [];
  const max = Math.max(1, ...rows.map((p) => p.totalDays));
  const anyAssigned = rows.some((p) => p.totalDays > 0);

  return (
    <div className="card">
      <h2>Fairness</h2>
      {!anyAssigned ? (
        <div className="empty-state">Assignment totals appear here after you generate a schedule.</div>
      ) : (
        <>
          <div className="chart-rows">
            {rows.map((p) => (
              <div className="chart-row" key={p.staffId}>
                <div className="chart-label">
                  <span className="name">{p.name}</span>
                  <span>
                    {p.totalDays}d · {p.weekendDays} wknd · w={p.weightedTotal.toFixed(1)}
                  </span>
                </div>
                <div className="bar-track">
                  <div
                    className="bar-seg"
                    style={{ width: `${(p.weekdayDays / max) * 100}%`, background: p.color }}
                    title={`${p.weekdayDays} weekday day(s)`}
                  />
                  <div
                    className="bar-seg weekend-seg"
                    style={{ width: `${(p.weekendDays / max) * 100}%`, background: p.color }}
                    title={`${p.weekendDays} weekend day(s)`}
                  />
                </div>
              </div>
            ))}
          </div>
          <div className="chart-legend">
            <span>
              <span className="key" /> Weekday
            </span>
            <span>
              <span className="key weekend-key" /> Weekend (×{stats?.weekendWeight ?? 1.5})
            </span>
            <span>Variance: {stats?.variance.toFixed(2)}</span>
          </div>
        </>
      )}
    </div>
  );
}
