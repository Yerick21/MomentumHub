namespace AssignmentWebApp.Models;

public class BoardState
{
    public string UserId { get; set; } = string.Empty;
    public string CompletedJson { get; set; } = "{}";
    public string NotesJson { get; set; } = "{}";
    public string CollapsedJson { get; set; } = "{}";
    public bool IsCompactColumns { get; set; }
}
