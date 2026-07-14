import type {
  FairnessStats,
  OverrideResponse,
  Schedule,
  StaffMember,
  StaffUpsert,
  UnavailableRange,
} from "./types";

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const res = await fetch(url, {
    headers: { "Content-Type": "application/json" },
    ...init,
  });
  if (!res.ok) {
    let message = `${res.status} ${res.statusText}`;
    try {
      const body = await res.json();
      if (body?.error) message = body.error;
      else if (body?.title) message = body.title;
    } catch {
      /* body was not JSON */
    }
    throw new Error(message);
  }
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

export const api = {
  // ----- staff -----
  getStaff: () => request<StaffMember[]>("/api/staff"),

  createStaff: (body: StaffUpsert) =>
    request<StaffMember>("/api/staff", { method: "POST", body: JSON.stringify(body) }),

  updateStaff: (id: number, body: StaffUpsert) =>
    request<StaffMember>(`/api/staff/${id}`, { method: "PUT", body: JSON.stringify(body) }),

  deleteStaff: (id: number) =>
    request<void>(`/api/staff/${id}`, { method: "DELETE" }),

  addUnavailability: (staffId: number, body: { startDate: string; endDate: string; reason?: string }) =>
    request<UnavailableRange>(`/api/staff/${staffId}/unavailability`, {
      method: "POST",
      body: JSON.stringify(body),
    }),

  deleteUnavailability: (staffId: number, rangeId: number) =>
    request<void>(`/api/staff/${staffId}/unavailability/${rangeId}`, { method: "DELETE" }),

  // ----- schedule -----
  getSchedule: (month: string) => request<Schedule>(`/api/schedule/${month}`),

  generateSchedule: (month: string, weekendWeight?: number) =>
    request<Schedule>("/api/schedule/generate", {
      method: "POST",
      body: JSON.stringify({ month, weekendWeight }),
    }),

  overrideDay: (month: string, date: string, staffId: number | null) =>
    request<OverrideResponse>(`/api/schedule/${month}/days/${date}`, {
      method: "PUT",
      body: JSON.stringify({ staffId }),
    }),

  getStats: (month: string) => request<FairnessStats>(`/api/schedule/${month}/stats`),
};
