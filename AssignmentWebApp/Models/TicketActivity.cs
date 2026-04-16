using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssignmentWebApp.Models;

public class TicketActivity
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    [ForeignKey(nameof(TicketId))]
    public Ticket Ticket { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public required string ActorUsername { get; set; }

    [Required]
    [MaxLength(100)]
    public required string Action { get; set; }

    [MaxLength(200)]
    public string? OldValue { get; set; }

    [MaxLength(200)]
    public string? NewValue { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
