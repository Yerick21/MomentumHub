using System.ComponentModel.DataAnnotations;

namespace AssignmentWebApp.Models;

public class ProductionTask
{
    public int Id { get; set; }

    public int IdeaId { get; set; }

    public ContentIdea Idea { get; set; } = null!;

    [MaxLength(40)]
    public string Type { get; set; } = "General";

    [MaxLength(40)]
    public string Status { get; set; } = "Pending";

    [MaxLength(200)]
    public string? Summary { get; set; }

    public DateTime? Due { get; set; }
}
