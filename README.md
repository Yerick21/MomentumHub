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

- `appsettings.Development.json.example` documents the shape of the configuration. Copy it to `appsettings.Development.json` only for local testing; the `.gitignore` keeps the real file out of source control.
- Rotate any leaked API keys immediately and purge them from build artifacts (delete `bin/` / `obj/` if you rebuild after inserting secrets).

## Sharing with recruiters / GitHub
1. Confirm `git status` is clean and `AssignmentWebApp/appsettings.Development.json` is ignored (no secrets staged).
2. `git init && git add . && git commit -m "Initial commit"`
3. Create an empty GitHub repo (via UI or `gh repo create <name> --public`).
4. `git remote add origin https://github.com/<you>/<repo>.git`
5. `git push -u origin main`

Include screenshots or a Loom walkthrough showcasing the Content Creation HQ, School Kanban board, and focus drawer to give recruiters context. Keep live credentials and private calendar feeds in GitHub Secrets if you add CI/CD later.

## Hardening checklist
- Never commit `.db` files, `bin/`, or `obj/`—the `.gitignore` already excludes them.
- Monitor GitHub secret scanning alerts and rotate credentials if anything slips through.
- Use per-environment `appsettings.{Environment}.json` or Azure/App Service settings for deployment; keep production secrets in the hosting platform, not the repo.
- Audit dependencies periodically (`dotnet list package --outdated`) and adopt Dependabot or Renovate once the repo lives on GitHub.
