namespace AssignmentWebApp.Models;

public class Assignment
{
    public string Date { get; set; } = "";
    public string Name { get; set; } = "";
    public string DueTime { get; set; } = "";
    public AssignmentSource Source { get; set; } = AssignmentSource.GoogleSheet;
    public string Description { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
}
