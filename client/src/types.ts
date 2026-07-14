export interface UnavailableRange {
  id: number;
  staffMemberId: number;
  startDate: string; // YYYY-MM-DD
  endDate: string; // YYYY-MM-DD
  reason?: string | null;
}

export interface StaffMember {
  id: number;
  name: string;
  role: string;
  color: string;
  maxConsecutiveDays: number;
  minRestDays: number;
  unavailableRanges: UnavailableRange[];
}

export interface StaffUpsert {
  name: string;
  role?: string;
  color?: string;
  maxConsecutiveDays?: number;
  minRestDays?: number;
}

export interface ScheduleDay {
  date: string; // YYYY-MM-DD
  staffId: number | null;
  isOverride: boolean;
  isWeekend: boolean;
  warnings: string[];
}

export interface ExclusionReason {
  staffId: number;
  staffName: string;
  reason: string;
}

export interface Conflict {
  date: string;
  reasons: ExclusionReason[];
}

export interface Schedule {
  month: string; // YYYY-MM
  generated: boolean;
  weekendWeight: number;
  days: ScheduleDay[];
  conflicts: Conflict[];
}

export interface OverrideResponse {
  day: ScheduleDay;
  warnings: string[];
}

export interface PersonStats {
  staffId: number;
  name: string;
  color: string;
  totalDays: number;
  weekdayDays: number;
  weekendDays: number;
  weightedTotal: number;
}

export interface FairnessStats {
  month: string;
  weekendWeight: number;
  perPerson: PersonStats[];
  variance: number;
}
