using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssignmentWebApp.Models;

public class Ticket
{
    public int Id { get; set; }

    public int TicketNumber { get; set; }

    [Required]
    [MaxLength(200)]
    public required string Title { get; set; }

    public string? Description { get; set; }

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public int? AssignedToUserId { get; set; }

    [ForeignKey(nameof(AssignedToUserId))]
    public TicketUser? AssignedTo { get; set; }

    [Required]
    [MaxLength(50)]
    public required string CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string TicketNumberFormatted => $"TKT-{TicketNumber:D3}";

    public List<TicketComment> Comments { get; set; } = new();
    public List<TicketActivity> Activities { get; set; } = new();
    public List<TicketWatch> Watches { get; set; } = new();
}
