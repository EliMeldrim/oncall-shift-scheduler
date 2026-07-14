import { useCallback, useEffect, useMemo, useState } from "react";
import { api } from "./api";
import type { FairnessStats, Schedule, StaffMember } from "./types";
import CalendarGrid from "./components/CalendarGrid";
import ConflictPanel from "./components/ConflictPanel";
import FairnessChart from "./components/FairnessChart";
import OverrideModal from "./components/OverrideModal";
import StaffPanel from "./components/StaffPanel";

function currentMonth(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
}

function shiftMonth(month: string, delta: number): string {
  const [y, m] = month.split("-").map(Number);
  const d = new Date(y, m - 1 + delta, 1);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}`;
}

function monthTitle(month: string): string {
  const [y, m] = month.split("-").map(Number);
  return new Date(y, m - 1, 1).toLocaleString(undefined, { month: "long", year: "numeric" });
}

export default function App() {
  const [month, setMonth] = useState(currentMonth);
  const [staff, setStaff] = useState<StaffMember[]>([]);
  const [schedule, setSchedule] = useState<Schedule | null>(null);
  const [stats, setStats] = useState<FairnessStats | null>(null);
  const [selectedDate, setSelectedDate] = useState<string | null>(null);
  const [generating, setGenerating] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const staffById = useMemo(
    () => new Map(staff.map((s) => [s.id, s])),
    [staff]
  );

  const refreshStaff = useCallback(async () => {
    try {
      setStaff(await api.getStaff());
    } catch (e) {
      setError((e as Error).message);
    }
  }, []);

  const refreshSchedule = useCallback(async (m: string) => {
    try {
      const [sched, st] = await Promise.all([api.getSchedule(m), api.getStats(m)]);
      setSchedule(sched);
      setStats(st);
    } catch (e) {
      setError((e as Error).message);
    }
  }, []);

  useEffect(() => {
    void refreshStaff();
  }, [refreshStaff]);

  useEffect(() => {
    setSchedule(null);
    setStats(null);
    void refreshSchedule(month);
  }, [month, refreshSchedule]);

  const handleGenerate = async () => {
    setGenerating(true);
    setError(null);
    try {
      const sched = await api.generateSchedule(month);
      setSchedule(sched);
      setStats(await api.getStats(month));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setGenerating(false);
    }
  };

  const handleStaffChanged = async () => {
    await refreshStaff();
    await refreshSchedule(month); // constraints affect conflict re-checks
  };

  const handleOverridden = async () => {
    await refreshSchedule(month);
  };

  return (
    <div className="app">
      <header className="app-header">
        <div>
          <h1>On-Call Shift Scheduler</h1>
          <p className="subtitle">Constraint-based fair rotation for clinical and engineering teams</p>
        </div>
        <div className="toolbar">
          <div className="month-nav">
            <button onClick={() => setMonth((m) => shiftMonth(m, -1))} aria-label="Previous month">
              ←
            </button>
            <span className="month-label">{monthTitle(month)}</span>
            <button onClick={() => setMonth((m) => shiftMonth(m, 1))} aria-label="Next month">
              →
            </button>
          </div>
          <button
            className="primary"
            onClick={handleGenerate}
            disabled={generating || staff.length === 0}
            title={staff.length === 0 ? "Add staff first" : "Generate (replaces this month)"}
          >
            {generating ? "Generating…" : schedule?.generated ? "Regenerate schedule" : "Generate schedule"}
          </button>
        </div>
      </header>

      {error && (
        <div className="error-banner" role="alert">
          <span>{error}</span>
          <button className="danger-ghost" onClick={() => setError(null)}>
            Dismiss
          </button>
        </div>
      )}

      <div className="layout">
        <main>
          {schedule && schedule.conflicts.length > 0 && (
            <ConflictPanel conflicts={schedule.conflicts} onSelectDate={setSelectedDate} />
          )}
          <CalendarGrid
            month={month}
            schedule={schedule}
            staffById={staffById}
            onSelectDate={setSelectedDate}
          />
        </main>
        <aside className="sidebar">
          <FairnessChart stats={stats} />
          <StaffPanel staff={staff} onChanged={handleStaffChanged} />
        </aside>
      </div>

      {selectedDate && (
        <OverrideModal
          month={month}
          date={selectedDate}
          staff={staff}
          currentStaffId={schedule?.days.find((d) => d.date === selectedDate)?.staffId ?? null}
          onClose={() => setSelectedDate(null)}
          onSaved={handleOverridden}
        />
      )}
    </div>
  );
}
