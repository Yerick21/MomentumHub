using System.ComponentModel.DataAnnotations;

namespace AssignmentWebApp.Models;

public class TicketUser
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public required string Username { get; set; }

    [Required]
    [MaxLength(7)]
    public required string Color { get; set; }
}
