using System.ComponentModel.DataAnnotations;

namespace AssignmentWebApp.Models;

public class Notification
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public required string Username { get; set; }

    [Required]
    [MaxLength(200)]
    public required string Title { get; set; }

    [Required]
    public required string Body { get; set; }

    [Required]
    [MaxLength(50)]
    public required string Type { get; set; }

    public int? TicketId { get; set; }

    public int? CommentId { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
