namespace AssignmentWebApp.Models;

public class BoardStateDto
{
    public HashSet<string> CompletedKeys { get; set; } = new();
    public Dictionary<string, string> Notes { get; set; } = new();
    public HashSet<string> CollapsedColumns { get; set; } = new();
    public bool IsCompactColumns { get; set; }
}
