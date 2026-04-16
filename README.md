# Assignment Web App

Creator-friendly dashboard built with .NET 8 Razor Components (Blazor Server). It combines a Content Creation HQ with a School workspace that aggregates Google Sheet deliverables plus Canvas ICS deadlines.

## Key features
- Sticky sidebar with quick jumps between Content Creation, School, and upcoming workspaces.
- AI-assisted idea studio on `/` with persona toggles, chat-style prompts, backlog persistence, and production lane tracking backed by EF Core + SQLite.
- School workspace that merges Google Sheets assignments with Canvas calendar items, grouped into Overdue / Today / Upcoming Kanban columns.
- Focus-mode drawer that surfaces Canvas descriptions, notes, reminders, and Notification API nudges.
- Shared board state via `/api/boardstate/{userId}` so column layout, notes, and completion data roam with the anonymous cookie user id.

## Getting started
1. `cd AssignmentWebApp`
2. Restore dependencies: `dotnet restore`
3. Ensure the SQLite database exists (generated automatically on first run) and run the app: `dotnet watch run`
4. Sign in (or keep the anonymous cookie) and start building content or reviewing assignments.

## Secrets & configuration
This repo ships with placeholder settings only. Provide real values via [.NET user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) or environment variables before running locally.

```bash
cd AssignmentWebApp
# Initialize once per machine
 dotnet user-secrets init
 
# Required secrets
 dotnet user-secrets set "AI:ApiKey" "sk-..."
 dotnet user-secrets set "Canvas:CalendarFeedUrl" "https://your-school.instructure.com/feeds/calendars/..."
# Optional Canvas OAuth fields (leave blank until you receive live credentials)
 dotnet user-secrets set "Canvas:ClientId" "..."
 dotnet user-secrets set "Canvas:ClientSecret" "..."  # add this key in code when OAuth is ready
```
