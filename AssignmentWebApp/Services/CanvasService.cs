using AssignmentWebApp.Models;
using Microsoft.Extensions.Options;

namespace AssignmentWebApp.Services;

public class CanvasService
{
    private readonly HttpClient _httpClient;
    private readonly CanvasOptions _options;

    public CanvasService(HttpClient httpClient, IOptions<CanvasOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<CanvasFocusItem> GetFocusDetailsAsync(Assignment assignment, CancellationToken cancellationToken = default)
    {
        await Task.Delay(350, cancellationToken);

        return new CanvasFocusItem
        {
            Title = assignment.Name,
            Course = "Canvas Placeholder Course",
            Module = "Week 4: Deep Work",
            Description = "Once Canvas OAuth is configured we'll pull the official instructions, rubric, and attachments right here.",
            DueAt = DateTime.TryParse(assignment.Date, out var parsed) ? parsed : null,
            Checklist = new[]
            {
                "Skim the requirements in Canvas",
                "Outline approach in notes",
                "Draft submission and proofread",
            },
            SubmissionUrl = BuildSubmissionUrl()
        };
    }

    private string BuildSubmissionUrl()
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            return "https://your-school.instructure.com/courses/123/assignments/456";
        }

        return _options.BaseUrl.TrimEnd('/') + "/courses/123/assignments/456";
    }
}
