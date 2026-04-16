using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssignmentWebApp.Models;

public class TicketComment
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    [ForeignKey(nameof(TicketId))]
    public Ticket Ticket { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public required string AuthorUsername { get; set; }

    [Required]
    [MaxLength(7)]
    public required string AuthorColor { get; set; }

    [Required]
    public required string Content { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? ParentCommentId { get; set; }

    [ForeignKey(nameof(ParentCommentId))]
    public TicketComment? ParentComment { get; set; }

    [InverseProperty(nameof(ParentComment))]
    public List<TicketComment> Replies { get; set; } = new();

    public List<Mention> Mentions { get; set; } = new();
}
