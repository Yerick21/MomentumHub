using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssignmentWebApp.Models;

public class Mention
{
    public int Id { get; set; }

    public int CommentId { get; set; }

    [ForeignKey(nameof(CommentId))]
    public TicketComment Comment { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public required string MentionedUsername { get; set; }
}
