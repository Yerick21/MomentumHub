# Assignment Web App – Change Log

## 2025-11-06
- Rebuilt the shell with a persistent sidebar (Content Creation, School, future spaces) and matching gradient styling.
- Redesigned `/` into a Content Creation dashboard featuring progress panels plus an idea backlog list.
- Added `/school` to surface the Google Sheets to-do list with relative due labels and supporting card styles.
- Improved `AssignmentService` with daily caching and cleaner CSV parsing to reduce calls to Google.
- Created persistent project context (`PROJECT_CONTEXT.md`) and this running summary log for future sessions.

## 2025-11-06 (Canvas focus scaffolding)
- Added Canvas configuration placeholders (`CanvasOptions`, appsettings) plus a typed `CanvasService` ready for OAuth and assignments API calls.
- Introduced a focus-mode drawer on the School tab that currently renders placeholder Canvas data so the UX is dialed in before tokens arrive.
- Updated styling to cover the new focus trigger, overlay, and checklist presentation.
- Documented the scaffolding in `PROJECT_CONTEXT.md` so future sessions know how to plug in real credentials.

## 2025-11-06 (Kanban board)
- Transformed the School list into a Kanban-style board (Overdue / Today / Upcoming) while keeping the Focus drawer action on each card.
- Added supporting CSS for Kanban columns, empty states, and responsive layout adjustments.

## 2025-11-06 (Canvas calendar feed)
- Wired up `CanvasCalendarService` with the provided ICS URL so Canvas deadlines automatically flow into the School board alongside sheet data.
- Added assignment source badges plus UI wiring so ICS items are labeled and focus mode still works.
- Upgraded focus mode for Canvas calendar items to surface the ICS description, location, quick checklist, and deep link so they feel actionable before OAuth support lands.
- Added a notes tab inside focus mode so you can capture per-assignment thoughts locally while reviewing the details.

## 2025-11-06 (Completion tracking)
- Introduced interactive checkboxes that track finished assignments, persist to localStorage, and move tasks into a dedicated "Done" column on the Kanban board.
- Styled completed cards (strikethrough + dimming) and disabled focus actions to reduce clutter once work is checked off.

## 2025-11-06 (Collapsible columns)
- Added per-column Hide/Show toggles with state persisted in localStorage so you can collapse lanes (e.g., Done or Upcoming) while staying focused on the current workload.
- Added a global "Compress columns" toggle that limits column height and adds internal scroll, making long columns easier to scan without losing content.

## 2025-11-06 (Shared board state)
- Added EF Core + SQLite persistence, exposing `/api/boardstate/{userId}` backed by `App_Data/app.db`, and assigned anonymous user ids via cookies instead of localStorage/JS.
- Updated the School page to load/save that shared state through HttpClient using the cookie id, so all board preferences sync across sessions/devices without prerendering issues.

## 2025-11-06 (Reminders)
- Added Notification API support with a focus-mode “Remind me” control (now anchored in the Notes tab) that schedules browser notifications (30 min/1 hr/3 hr) after requesting permission.

## 2025-11-09 (Content AI workspace)
- Rebuilt `/` into an AI-assisted Content Creation HQ with persona chips, mode toggles, and a chat-style assistant that calls `/api/brainstorm` to auto-insert ideas and production tasks.
- Added EF Core tables (`ContentIdeas`, `ProductionTasks`, `IdeaNotes`) plus DTOs/endpoints so the backlog + plan persist across sessions.
- Introduced `OpenAiAssistantClient` + `ContentBrainstormService`, pulling config from `AI` settings to talk to OpenAI (with graceful fallbacks when no key is present).
- Wired up manual idea capture with an inline form that posts to `/api/content/ideas`, so the backlog is useful even without hitting the AI assistant.

## 2026-04-16 (Ticketing System)
- Added new Tickets workspace (`/tickets`) for managing project tickets with your team.
- Created ticket entities: `Ticket`, `TicketUser`, `TicketPriority` (High/Medium/Low), `TicketStatus` (Open/InProgress/Review/Done).
- Tickets auto-assign sequential numbers in format `TKT-001`, `TKT-002`, etc.
- 4-column Kanban board with drag-and-drop support between columns.
- Click-to-edit tickets with full CRUD (create, read, update, delete).
- Filter tickets by assignee or priority.
- Seeded default users: Yerick, Aleph, Sabian, Reuel with distinct colors.
- API endpoints: `/api/tickets`, `/api/ticket-users` with full CRUD operations.
- EF Core migration created for `Tickets` and `TicketUsers` tables.

## 2026-04-16 (Collaboration Features)
- Added threaded comments on tickets with @mention support.
- Added activity log tracking all ticket changes (created, assigned, status/priority changes, comments).
- Added watch/subscribe functionality - ticket creator and assignee auto-watch.
- Added notifications system for mentions, assignments, comments, and status changes.
- New notification bell in header with dropdown panel.
- User selector dropdown to simulate logged-in user for notifications.
- New API endpoints: `/api/tickets/{id}/comments`, `/api/tickets/{id}/activity`, `/api/tickets/{id}/watch`, `/api/notifications`.
- Only ticket creator or assignee can delete comments (permission check).
- Threaded replies shown inline under parent comments.
- @mentions highlighted in comments and trigger notifications.
