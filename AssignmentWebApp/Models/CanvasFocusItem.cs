namespace AssignmentWebApp.Models;

public class CanvasFocusItem
{
    public string Title { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? DueAt { get; set; }
    public IReadOnlyList<string> Checklist { get; set; } = Array.Empty<string>();
    public string SubmissionUrl { get; set; } = string.Empty;
}
