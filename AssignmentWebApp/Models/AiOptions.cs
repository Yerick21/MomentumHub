namespace AssignmentWebApp.Models;

public class AiOptions
{
    public string Provider { get; set; } = "OpenAI";

    public string? ApiKey { get; set; }

    public string Model { get; set; } = "gpt-4o-mini";
}
