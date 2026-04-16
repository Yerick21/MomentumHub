# Assignment Web App – Shared Context

**Collaboration style:** Pair programming between the user and Codex (GPT-5). Tasks should be approached collaboratively: we ideate together, Codex implements changes, and we review iterations in tight loops.

## Project snapshot
- **Stack:** .NET 8 Razor Components (Blazor server), C#, minimal API host.
- **Purpose:** Provide a creator-focused dashboard with multiple workspaces (Content Creation, School, upcoming spaces) and surface daily school tasks from a Google Sheet.
- **Key services:** `AssignmentService` pulls CSV data from the Google Sheets publish URL, now cached per day to avoid repeat fetches.
- **Canvas scaffolding:** `CanvasService` handles future OAuth assignment calls, `CanvasCalendarService` ingests the ICS feed so deadlines show up even before API access, all configured via `CanvasOptions`.
- **Board state storage:** EF Core + SQLite (`App_Data/app.db`) store completion, notes, column layout, and compact settings per user; cookies assign anonymous ids and `/api/boardstate/{userId}` exposes the data.
- **Layouts & Styling:** `MainLayout` delivers a sticky sidebar (`NavMenu`) and content area styled via `wwwroot/app.css`, which holds global theme tokens plus the new workspace styles and focus drawer.

## Current features (2025-11-06)
1. **Sidebar navigation** with tabs for Content Creation (`/`) and School (`/school`), plus a placeholder section for future spaces.
2. **Content Creation workspace** (`Home.razor`) now doubles as an AI-powered dashboard: persona selector, chat-style co-worker, manual idea composer, auto-inserted backlog, and production task list persisted via EF Core.
3. **School workspace** (`School.razor`) that loads to-do items from Google Sheets, sorts them by date/time, and displays relative due labels.
4. **Styling refresh** aligning both tabs to a cohesive dark creator-HQ theme (cards, pills, idea board, to-do list controls).
5. **Focus mode preview** on the School tab that opens a Canvas-inspired drawer fed by placeholder data until OAuth credentials are provided, plus a three-column Kanban board (Overdue / Today / Upcoming) for at-a-glance planning and ICS-backed assignments.
6. **Canvas ICS focus data** — calendar events now pass description, location, and direct links into focus mode so those items feel rich even before OAuth.
7. **Focus notes tab + completion board** lets us capture per-assignment personal notes, mark tasks done, collapse columns, compress lanes, and now sync all of that state through the SQLite-backed `/api/boardstate` API keyed by a cookie-based user id. The notes tab doubles as the reminder hub, offering Notification API nudges (30 min / 1 hr / 3 hr) inside focus mode.

## Working agreements
- Keep the summary log (`SUMMARY.md`) updated at the end of each feature/change.
- Maintain coder-friendly comments only when logic is non-obvious.
- Favor incremental UI/UX polish while keeping the Google Sheets integration reliable.
- Document notable decisions or TODOs here so future sessions start with context.

## Open ideas / parking lot
- Wire the Content Creation backlog to external sources (Notion, Airtable) or allow manual CRUD beyond AI inserts.
- Expand production tasks into full workflow (status changes, drag/drop) and surface due reminders.
- Extend the sidebar with additional spaces (e.g., Life Admin, Fitness) once requirements emerge.
- Add completion state tracking for School tasks if write access to the sheet is introduced.
- Swap the Canvas focus-mode mock for live OAuth-powered data once the school issues credentials.
