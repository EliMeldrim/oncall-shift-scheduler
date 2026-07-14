import { useState } from "react";
import { api } from "../api";
import type { StaffMember } from "../types";

interface Props {
  month: string;
  date: string;
  staff: StaffMember[];
  currentStaffId: number | null;
  onClose: () => void;
  onSaved: () => Promise<void> | void;
}

export default function OverrideModal({ month, date, staff, currentStaffId, onClose, onSaved }: Props) {
  const [staffId, setStaffId] = useState<number | null>(currentStaffId);
  const [warnings, setWarnings] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const save = async (id: number | null) => {
    setSaving(true);
    setError(null);
    try {
      const res = await api.overrideDay(month, date, id);
      await onSaved();
      if (res.warnings.length > 0) {
        // Override is applied, but flag the violations it caused.
        setWarnings(res.warnings);
        setSaved(true);
      } else {
        onClose();
      }
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setSaving(false);
    }
  };

  const pretty = new Date(date + "T00:00:00").toLocaleDateString(undefined, {
    weekday: "long",
    month: "long",
    day: "numeric",
  });

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()} role="dialog" aria-modal="true">
        <h3>Override {date}</h3>
        <p className="modal-sub">{pretty} — manual assignments are allowed to break constraints, but violations are flagged.</p>

        {error && <ul className="warning-list"><li>{error}</li></ul>}

        {warnings.length > 0 && (
          <ul className="warning-list">
            {warnings.map((w, i) => (
              <li key={i}>{w}</li>
            ))}
          </ul>
        )}

        {saved ? (
          <div className="form-actions">
            <button className="primary" onClick={onClose}>
              Saved with warnings — close
            </button>
          </div>
        ) : (
          <>
            <select
              value={staffId ?? ""}
              onChange={(e) => setStaffId(e.target.value === "" ? null : Number(e.target.value))}
              aria-label="Assignee"
            >
              <option value="">— Unassigned —</option>
              {staff.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.name}
                  {s.role ? ` (${s.role})` : ""}
                </option>
              ))}
            </select>
            <div className="form-actions">
              <button onClick={onClose} disabled={saving}>
                Cancel
              </button>
              {currentStaffId !== null && (
                <button className="danger-ghost" onClick={() => save(null)} disabled={saving}>
                  Clear assignment
                </button>
              )}
              <button className="primary" onClick={() => save(staffId)} disabled={saving}>
                {saving ? "Saving…" : "Save"}
              </button>
            </div>
          </>
        )}
      </div>
    </div>
  );
}
