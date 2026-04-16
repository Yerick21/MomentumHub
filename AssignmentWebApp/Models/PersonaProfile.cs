using System;
using System.Linq;

namespace AssignmentWebApp.Models;

public record PersonaProfile(
    string Id,
    string Name,
    string Tagline,
    string Tone,
    string Focus,
    string[] DefaultCommands);

public static class PersonaCatalog
{
    private static readonly PersonaProfile[] Items =
    [
        new(
            "strategist",
            "Content Strategist",
            "Data-obsessed planner who pairs insights with action plans",
            "Analytical but encouraging",
            "Channel mix, positioning, KPI guardrails",
            new[] { "brainstorm", "outline", "sponsor-fit" }
        ),
        new(
            "storyboarder",
            "Storyboard Artist",
            "Turns loose sparks into cinematic beats and b-roll plans",
            "Visual, energetic, hook-focused",
            "Open loops, narrative arcs, pacing",
            new[] { "hook-lab", "outline", "shotlist" }
        ),
        new(
            "editor",
            "Post-Production Editor",
            "Preps edit timelines, punch-ups, and delivery checklists",
            "Direct, detail-heavy",
            "Workflow efficiency, version control, review cycles",
            new[] { "revision-plan", "thumbnail", "cta" }
        ),
        new(
            "sponsor",
            "Sponsor Scout",
            "Matches ideas to partner requirements without killing the vibe",
            "Pragmatic with marketing flair",
            "Integrations, legal beats, deliverable tracking",
            new[] { "sponsor-fit", "brief", "asset-list" }
        )
    ];

    public static IReadOnlyList<PersonaProfile> GetAll() => Items;

    public static PersonaProfile? GetById(string? id) => Items.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}
