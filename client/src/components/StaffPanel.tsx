import { useState } from "react";
import { api } from "../api";
import type { StaffMember } from "../types";

interface Props {
  staff: StaffMember[];
  onChanged: () => Promise<void> | void;
}

const PALETTE = ["#3b6ff0", "#0ea5a4", "#e0662e", "#8b5cf6", "#c0396f", "#5a8f29", "#b58900", "#d64550"];

export default function StaffPanel({ staff, onChanged }: Props) {
  const [adding, setAdding] = useState(false);
  const [expandedId, setExpandedId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  const run = async (action: () => Promise<unknown>) => {
    setError(null);
    try {
      await action();
      await onChanged();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  return (
    <div className="card">
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 12 }}>
        <h2 style={{ margin: 0 }}>Staff</h2>
        <button onClick={() => setAdding((a) => !a)}>{adding ? "Close" : "+ Add"}</button>
      </div>

      {error && (
        <p className="muted" style={{ color: "var(--danger)" }} role="alert">
          {error}
        </p>
      )}

      {adding && (
        <AddStaffForm
          nextColor={PALETTE[staff.length % PALETTE.length]}
          onSubmit={async (name, role, color) => {
            await run(() => api.createStaff({ name, role, color }));
            setAdding(false);
          }}
        />
      )}

      {staff.length === 0 && !adding && (
        <div className="empty-state">No staff yet. Add your team to start scheduling.</div>
      )}

      <div className="staff-list">
        {staff.map((s) => (
          <StaffItem
            key={s.id}
            staff={s}
            expanded={expandedId === s.id}
            onToggle={() => setExpandedId((id) => (id === s.id ? null : s.id))}
            run={run}
          />
        ))}
      </div>
    </div>
  );
}

function AddStaffForm({
  nextColor,
  onSubmit,
}: {
  nextColor: string;
  onSubmit: (name: string, role: string, color: string) => Promise<void>;
}) {
  const [name, setName] = useState("");
  const [role, setRole] = useState("");
  const [color, setColor] = useState(nextColor);

  return (
    <form
      className="form-grid"
      onSubmit={async (e) => {
        e.preventDefault();
        if (!name.trim()) return;
        await onSubmit(name.trim(), role.trim(), color);
        setName("");
        setRole("");
      }}
    >
      <div className="field-row">
        <input type="text" placeholder="Name" value={name} onChange={(e) => setName(e.target.value)} required />
      </div>
      <div className="field-row">
        <input type="text" placeholder="Role (e.g. Attending, SRE)" value={role} onChange={(e) => setRole(e.target.value)} />
        <input type="color" value={color} onChange={(e) => setColor(e.target.value)} aria-label="Color" />
      </div>
      <div className="form-actions">
        <button type="submit" className="primary">
          Add staff member
        </button>
      </div>
    </form>
  );
}

function StaffItem({
  staff,
  expanded,
  onToggle,
  run,
}: {
  staff: StaffMember;
  expanded: boolean;
  onToggle: () => void;
  run: (action: () => Promise<unknown>) => Promise<void>;
}) {
  const [name, setName] = useState(staff.name);
  const [role, setRole] = useState(staff.role);
  const [color, setColor] = useState(staff.color);
  const [maxConsec, setMaxConsec] = useState(staff.maxConsecutiveDays);
  const [minRest, setMinRest] = useState(staff.minRestDays);
  const [rangeStart, setRangeStart] = useState("");
  const [rangeEnd, setRangeEnd] = useState("");
  const [rangeReason, setRangeReason] = useState("");

  const saveDetails = () =>
    run(() =>
      api.updateStaff(staff.id, {
        name: name.trim() || staff.name,
        role: role.trim(),
        color,
        maxConsecutiveDays: maxConsec,
        minRestDays: minRest,
      })
    );

  return (
    <div className="staff-item">
      <div className="staff-row">
        <span className="swatch" style={{ background: staff.color }} />
        <span className="staff-name">
          {staff.name}
          {staff.role && <span className="staff-role"> · {staff.role}</span>}
        </span>
        <button onClick={onToggle}>{expanded ? "Done" : "Edit"}</button>
      </div>

      {expanded && (
        <div className="staff-detail">
          <div className="field-row">
            <label>Name</label>
            <input type="text" value={name} onChange={(e) => setName(e.target.value)} />
          </div>
          <div className="field-row">
            <label>Role</label>
            <input type="text" value={role} onChange={(e) => setRole(e.target.value)} />
          </div>
          <div className="field-row">
            <label>Color</label>
            <input type="color" value={color} onChange={(e) => setColor(e.target.value)} />
          </div>
          <div className="field-row">
            <label>Max consecutive</label>
            <input
              type="number"
              min={1}
              max={31}
              value={maxConsec}
              onChange={(e) => setMaxConsec(Number(e.target.value))}
            />
          </div>
          <div className="field-row">
            <label>Min rest days</label>
            <input
              type="number"
              min={0}
              max={31}
              value={minRest}
              onChange={(e) => setMinRest(Number(e.target.value))}
            />
          </div>
          <div className="form-actions">
            <button className="danger-ghost" onClick={() => run(() => api.deleteStaff(staff.id))}>
              Delete
            </button>
            <button className="primary" onClick={saveDetails}>
              Save changes
            </button>
          </div>

          <div>
            <label className="muted" style={{ fontWeight: 600 }}>
              Unavailable dates
            </label>
            <div className="unavail-list" style={{ marginTop: 6 }}>
              {staff.unavailableRanges.length === 0 && <span className="muted">None</span>}
              {staff.unavailableRanges.map((r) => (
                <div className="unavail-item" key={r.id}>
                  <span>
                    {r.startDate} → {r.endDate}
                    {r.reason ? ` · ${r.reason}` : ""}
                  </span>
                  <button
                    className="danger-ghost"
                    onClick={() => run(() => api.deleteUnavailability(staff.id, r.id))}
                    aria-label="Remove range"
                  >
                    ×
                  </button>
                </div>
              ))}
            </div>
          </div>

          <div className="add-range">
            <input type="date" value={rangeStart} onChange={(e) => setRangeStart(e.target.value)} aria-label="From" />
            <input type="date" value={rangeEnd} onChange={(e) => setRangeEnd(e.target.value)} aria-label="To" />
            <input
              type="text"
              placeholder="Reason (optional)"
              value={rangeReason}
              onChange={(e) => setRangeReason(e.target.value)}
              style={{ flex: 1, minWidth: 110 }}
            />
            <button
              disabled={!rangeStart || !rangeEnd}
              onClick={async () => {
                await run(() =>
                  api.addUnavailability(staff.id, {
                    startDate: rangeStart,
                    endDate: rangeEnd,
                    reason: rangeReason.trim() || undefined,
                  })
                );
                setRangeStart("");
                setRangeEnd("");
                setRangeReason("");
              }}
            >
              Add range
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
