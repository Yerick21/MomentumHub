using System.ComponentModel.DataAnnotations;

namespace AssignmentWebApp.Models;

public class IdeaNote
{
    public int Id { get; set; }

    public int IdeaId { get; set; }

    public ContentIdea Idea { get; set; } = null!;

    [MaxLength(20)]
    public string Role { get; set; } = "assistant";

    [MaxLength(40)]
    public string Persona { get; set; } = "strategist";

    [MaxLength(2000)]
    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
