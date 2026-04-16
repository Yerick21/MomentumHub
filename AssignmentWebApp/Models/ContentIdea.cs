using System.ComponentModel.DataAnnotations;

namespace AssignmentWebApp.Models;

public class ContentIdea
{
    public int Id { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Summary { get; set; }

    [MaxLength(50)]
    public string Channel { get; set; } = "General";

    [MaxLength(50)]
    public string Stage { get; set; } = "Brainstorm";

    [MaxLength(50)]
    public string? PersonaOrigin { get; set; }

    [MaxLength(100)]
    public string? EnergyLevel { get; set; }

    [MaxLength(100)]
    public string? SponsorFit { get; set; }

    [MaxLength(200)]
    public string? Tags { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<ProductionTask> Tasks { get; set; } = new List<ProductionTask>();

    public ICollection<IdeaNote> Notes { get; set; } = new List<IdeaNote>();
}
