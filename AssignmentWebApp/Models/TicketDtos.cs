namespace AssignmentWebApp.Models;

public class CreateTicketRequest
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public int? AssignedToUserId { get; set; }

    public string CreatedBy { get; set; } = string.Empty;
}

public class UpdateTicketRequest
{
    public string? Title { get; set; }

    public string? Description { get; set; }

    public TicketPriority? Priority { get; set; }

    public TicketStatus? Status { get; set; }

    public int? AssignedToUserId { get; set; }
}

public record TicketDto(
    int Id,
    int TicketNumber,
    string TicketNumberFormatted,
    string Title,
    string? Description,
    TicketPriority Priority,
    TicketStatus Status,
    int? AssignedToUserId,
    string? AssignedToUsername,
    string? AssignedToColor,
    string CreatedBy,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static TicketDto FromEntity(Ticket ticket) => new(
        ticket.Id,
        ticket.TicketNumber,
        ticket.TicketNumberFormatted,
        ticket.Title,
        ticket.Description,
        ticket.Priority,
        ticket.Status,
        ticket.AssignedToUserId,
        ticket.AssignedTo?.Username,
        ticket.AssignedTo?.Color,
        ticket.CreatedBy,
        ticket.CreatedAt,
        ticket.UpdatedAt);
}

public record TicketUserDto(
    int Id,
    string Username,
    string Color)
{
    public static TicketUserDto FromEntity(TicketUser user) => new(
        user.Id,
        user.Username,
        user.Color);
}

public class CreateTicketUserRequest
{
    public string Username { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;
}

public class CreateCommentRequest
{
    public string Content { get; set; } = string.Empty;

    public int? ParentCommentId { get; set; }
}

public record TicketCommentDto(
    int Id,
    int TicketId,
    string AuthorUsername,
    string AuthorColor,
    string Content,
    DateTime CreatedAt,
    int? ParentCommentId,
    List<TicketCommentDto> Replies)
{
    public static TicketCommentDto FromEntity(TicketComment comment) => new(
        comment.Id,
        comment.TicketId,
        comment.AuthorUsername,
        comment.AuthorColor,
        comment.Content,
        comment.CreatedAt,
        comment.ParentCommentId,
        comment.Replies.OrderBy(r => r.CreatedAt).Select(FromEntity).ToList());
}

public record TicketActivityDto(
    int Id,
    string ActorUsername,
    string Action,
    string? OldValue,
    string? NewValue,
    DateTime CreatedAt)
{
    public static TicketActivityDto FromEntity(TicketActivity activity) => new(
        activity.Id,
        activity.ActorUsername,
        activity.Action,
        activity.OldValue,
        activity.NewValue,
        activity.CreatedAt);
}

public record TicketWatchDto(
    int TicketId,
    int UserId,
    string Username,
    string Color)
{
    public static TicketWatchDto FromEntity(TicketWatch watch) => new(
        watch.TicketId,
        watch.UserId,
        watch.User.Username,
        watch.User.Color);
}

public record NotificationDto(
    int Id,
    string Username,
    string Title,
    string Body,
    string Type,
    int? TicketId,
    string? TicketNumberFormatted,
    int? CommentId,
    bool IsRead,
    DateTime CreatedAt)
{
    public static NotificationDto FromEntity(Notification notification, string? ticketNumberFormatted = null) => new(
        notification.Id,
        notification.Username,
        notification.Title,
        notification.Body,
        notification.Type,
        notification.TicketId,
        ticketNumberFormatted,
        notification.CommentId,
        notification.IsRead,
        notification.CreatedAt);
}

public record TicketDetailDto(
    int Id,
    int TicketNumber,
    string TicketNumberFormatted,
    string Title,
    string? Description,
    TicketPriority Priority,
    TicketStatus Status,
    int? AssignedToUserId,
    string? AssignedToUsername,
    string? AssignedToColor,
    string CreatedBy,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<TicketCommentDto> Comments,
    List<TicketActivityDto> Activities,
    List<TicketWatchDto> Watchers,
    bool IsWatching)
{
    public static TicketDetailDto FromEntity(Ticket ticket, int? currentUserId = null) => new(
        ticket.Id,
        ticket.TicketNumber,
        ticket.TicketNumberFormatted,
        ticket.Title,
        ticket.Description,
        ticket.Priority,
        ticket.Status,
        ticket.AssignedToUserId,
        ticket.AssignedTo?.Username,
        ticket.AssignedTo?.Color,
        ticket.CreatedBy,
        ticket.CreatedAt,
        ticket.UpdatedAt,
        BuildCommentTree(ticket.Comments),
        ticket.Activities.OrderByDescending(a => a.CreatedAt).Select(TicketActivityDto.FromEntity).ToList(),
        ticket.Watches.Select(TicketWatchDto.FromEntity).ToList(),
        currentUserId.HasValue && ticket.Watches.Any(w => w.UserId == currentUserId.Value));
    
    private static List<TicketCommentDto> BuildCommentTree(List<TicketComment> comments)
    {
        var topLevel = comments.Where(c => c.ParentCommentId == null).ToList();
        return topLevel
            .OrderBy(c => c.CreatedAt)
            .Select(c => TicketCommentDto.FromEntity(c))
            .ToList();
    }
}
