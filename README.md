# On-Call Shift Scheduler

A full-stack, constraint-based on-call rotation generator for clinical and engineering teams. Define your team and each person's constraints (unavailable dates, max consecutive on-call days, minimum rest between blocks), then generate a fair monthly rotation with one click — with conflicts surfaced, manual overrides, and per-person fairness statistics.

- **Backend:** ASP.NET Core 8 Web API + Entity Framework Core + SQLite
- **Frontend:** React 18 + Vite + TypeScript (no UI framework — hand-rolled, light/dark aware)

## The scheduling algorithm

The engine (`SchedulingService`) is a pure, deterministic **greedy fair-rotation** algorithm:

1. Days of the month are processed in order. For each day, every staff member is checked for eligibility:
   - not inside an **unavailable date range**,
   - would not exceed their **max consecutive on-call days**,
   - has had their **minimum rest days** since their last on-call block.
2. Among eligible staff, the person with the **lowest weighted total** so far is assigned. Weekends count more than weekdays (default weight **1.5×**) so weekend duty is spread fairly, not just raw day counts. Ties break by least-recently-assigned, then by staff id — so output is deterministic for identical inputs.
3. If **nobody** is eligible, the day is left unassigned and reported as a **conflict**, with the exclusion reason for every person.

Manual overrides are always allowed but re-validated: any constraint violations the override causes are returned (and displayed) as warnings rather than being rejected.

The engine has no I/O or persistence dependencies and is covered by xUnit tests (constraint exclusions, max-consecutive enforcement, rest enforcement, fairness distribution, weekend weighting, no-eligible-person conflicts, determinism, override validation).

## Features

- Staff CRUD with per-person color, role, and constraints
- Unavailability date ranges (add/remove) per person
- One-click schedule generation per month; regenerating replaces the month
- Weekday/weekend distinction with configurable weekend fairness weight
- Conflict list with per-person exclusion reasons; click-through to resolve
- Manual override for any day (assign or clear) with violation warnings
- Fairness bar chart: per-person totals with weekend split and variance
- Month calendar with color chips, override/warning/conflict badges
- Light/dark theme via `prefers-color-scheme`

## Project structure

```
oncall-shift-scheduler/
├── server/
│   ├── OnCallScheduler.sln
│   ├── src/OnCallScheduler.Api/        # Web API, EF Core models, scheduling engine
│   └── tests/OnCallScheduler.Tests/    # xUnit tests for the scheduling engine
└── client/                             # React 18 + Vite + TypeScript SPA
```

## API endpoints

| Method | Route | Description |
| --- | --- | --- |
| GET | `/api/staff` | List staff with constraints and unavailability |
| GET | `/api/staff/{id}` | Get one staff member |
| POST | `/api/staff` | Create staff member |
| PUT | `/api/staff/{id}` | Update staff member / constraints |
| DELETE | `/api/staff/{id}` | Delete staff member |
| POST | `/api/staff/{id}/unavailability` | Add an unavailable date range |
| DELETE | `/api/staff/{id}/unavailability/{rangeId}` | Remove an unavailable range |
| POST | `/api/schedule/generate` | Generate (replace) a month — body: `{ "month": "YYYY-MM", "weekendWeight": 1.5 }` |
| GET | `/api/schedule/{month}` | Get persisted schedule + conflicts + warnings |
| PUT | `/api/schedule/{month}/days/{date}` | Manual override — body: `{ "staffId": 3 }` or `{ "staffId": null }` to clear |
| GET | `/api/schedule/{month}/stats` | Per-person fairness stats + variance |

Swagger UI is available at `http://localhost:5087/swagger` while the API runs in development.

## Running it

### Backend (port 5087)

```bash
cd server
dotnet run --project src/OnCallScheduler.Api
```

The SQLite database (`scheduler.db`) is created automatically on first run.

### Frontend (port 5173)

```bash
cd client
npm install
npm run dev
```

Open `http://localhost:5173`. The Vite dev server proxies `/api/*` to `http://localhost:5087`.

## Tests

```bash
cd server
dotnet test
```

## Screenshots

<!-- screenshot: month calendar with color chips and conflict badges -->

<!-- screenshot: conflict panel with per-person exclusion reasons -->

<!-- screenshot: manual override modal with constraint warnings -->

<!-- screenshot: fairness bar chart with weekend split -->

<!-- screenshot: staff panel with constraints and unavailability ranges -->
