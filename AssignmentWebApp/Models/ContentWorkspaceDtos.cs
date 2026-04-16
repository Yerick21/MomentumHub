using System;

namespace AssignmentWebApp.Models;

public class BrainstormRequestDto
{
    public string? PersonaId { get; set; }

    public string Prompt { get; set; } = string.Empty;

    public string? Mode { get; set; }

    public bool AutoInsert { get; set; } = true;
}

public class BrainstormResponseDto
{
    public PersonaProfile? Persona { get; set; }

    public string Reply { get; set; } = string.Empty;

    public List<IdeaSummaryDto> Ideas { get; set; } = new();

    public List<ProductionTaskDto> Tasks { get; set; } = new();
}

public class CreateIdeaRequest
{
    public string Title { get; set; } = string.Empty;

    public string Channel { get; set; } = "YouTube";

    public string Stage { get; set; } = "Brainstorm";

    public string? Summary { get; set; }

    public string? EnergyLevel { get; set; }

    public string? SponsorFit { get; set; }

    public string? Tags { get; set; }
}

public record IdeaSummaryDto(
    int Id,
    string Title,
    string? Summary,
    string Channel,
    string Stage,
    string? PersonaOrigin,
    string? EnergyLevel,
    string? SponsorFit,
    string? Tags,
    DateTime CreatedAt)
{
    public static IdeaSummaryDto FromEntity(ContentIdea idea) => new(
        idea.Id,
        idea.Title,
        idea.Summary,
        idea.Channel,
        idea.Stage,
        idea.PersonaOrigin,
        idea.EnergyLevel,
        idea.SponsorFit,
        idea.Tags,
        idea.CreatedAt);
}

public record ProductionTaskDto(
    int Id,
    int IdeaId,
    string Type,
    string Status,
    string? Summary,
    DateTime? Due)
{
    public static ProductionTaskDto FromEntity(ProductionTask task) => new(
        task.Id,
        task.IdeaId,
        task.Type,
        task.Status,
        task.Summary,
        task.Due);
}
