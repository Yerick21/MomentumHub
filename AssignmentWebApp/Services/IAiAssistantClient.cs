using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssignmentWebApp.Models;
using Microsoft.Extensions.Options;

namespace AssignmentWebApp.Services;

public interface IAiAssistantClient
{
    bool IsConfigured { get; }

    Task<AiAssistantResult> GenerateAsync(AiAssistantRequest request, CancellationToken token);
}

public sealed class OpenAiAssistantClient : IAiAssistantClient
{
    private readonly HttpClient _httpClient;
    private readonly AiOptions _options;

    public OpenAiAssistantClient(HttpClient httpClient, IOptions<AiOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

    public async Task<AiAssistantResult> GenerateAsync(AiAssistantRequest request, CancellationToken token)
    {
        if (!IsConfigured)
        {
            return AiAssistantResult.CreateFallback(request);
        }

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _options.ApiKey);

        var payload = new
        {
            model = string.IsNullOrWhiteSpace(_options.Model) ? "gpt-4o-mini" : _options.Model,
            temperature = 0.7,
            messages = new object[]
            {
                new { role = "system", content = BuildSystemPrompt(request) },
                new { role = "user", content = request.Prompt }
            },
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "content_planner_schema",
                    schema = BuildSchema()
                }
            }
        };

        httpRequest.Content = JsonContent.Create(payload);

        using var response = await _httpClient.SendAsync(httpRequest, token);
        response.EnsureSuccessStatusCode();
        var raw = await response.Content.ReadAsStringAsync(token);
        var parsed = JsonSerializer.Deserialize<OpenAiResponse>(raw, AiSerialization.Options);
        var content = parsed?.Choices?.FirstOrDefault()?.Message?.Content;
        if (string.IsNullOrWhiteSpace(content))
        {
            return AiAssistantResult.CreateFallback(request);
        }

        return AiAssistantResult.Parse(content);
    }

    private static string BuildSystemPrompt(AiAssistantRequest request)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are a content-team co-worker who responds with strategic but practical brainstorm plans.");
        sb.Append("Persona: ").Append(request.Persona?.Name ?? "Generalist").AppendLine(".");
        if (!string.IsNullOrWhiteSpace(request.Persona?.Focus))
        {
            sb.Append("Focus: ").AppendLine(request.Persona!.Focus);
        }
        if (!string.IsNullOrWhiteSpace(request.Mode))
        {
            sb.Append("Mode: ").AppendLine(request.Mode);
        }
        sb.AppendLine("Always return valid JSON that matches the provided schema. Keep reply concise.");
        return sb.ToString();
    }

    private static object BuildSchema() => new
    {
        type = "object",
        additionalProperties = false,
        required = new[] { "reply", "ideas", "tasks" },
        properties = new
        {
            reply = new { type = "string" },
            ideas = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    additionalProperties = false,
                    required = new[] { "title", "summary", "channel", "stage" },
                    properties = new
                    {
                        title = new { type = "string" },
                        summary = new { type = "string" },
                        channel = new { type = "string" },
                        stage = new { type = "string" },
                        energyLevel = new { type = "string" },
                        sponsorFit = new { type = "string" },
                        tags = new { type = "string" }
                    }
                }
            },
            tasks = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    additionalProperties = false,
                    required = new[] { "title", "type", "status" },
                    properties = new
                    {
                        title = new { type = "string" },
                        type = new { type = "string" },
                        status = new { type = "string" },
                        relatedIdea = new { type = "string" },
                        due = new { type = "string" },
                        notes = new { type = "string" }
                    }
                }
            }
        }
    };
}

public record AiAssistantRequest(
    PersonaProfile? Persona,
    string Prompt,
    string Mode,
    IReadOnlyCollection<ContentIdea> ExistingIdeas);

public record AiAssistantResult(
    string Reply,
    IReadOnlyList<AiIdeaSuggestion> Ideas,
    IReadOnlyList<AiTaskSuggestion> Tasks)
{
    public static AiAssistantResult Parse(string json)
    {
        var payload = JsonSerializer.Deserialize<AssistantPayload>(json, AiSerialization.Options);
        if (payload is null)
        {
            return CreateFallback();
        }

        return new AiAssistantResult(
            payload.Reply ?? "Here's a starting point.",
            payload.Ideas?.Select(i => new AiIdeaSuggestion(
                i.Title ?? "Untitled",
                i.Summary ?? string.Empty,
                i.Channel ?? "General",
                i.Stage ?? "Brainstorm",
                i.EnergyLevel,
                i.SponsorFit,
                i.Tags)).ToArray() ?? Array.Empty<AiIdeaSuggestion>(),
            payload.Tasks?.Select(t => new AiTaskSuggestion(
                t.Title ?? "Task",
                t.Type ?? "General",
                t.Status ?? "Pending",
                t.RelatedIdea,
                t.Due,
                t.Notes)).ToArray() ?? Array.Empty<AiTaskSuggestion>());
    }

    public static AiAssistantResult CreateFallback(AiAssistantRequest? request = null)
    {
        var idea = new AiIdeaSuggestion(
            "Brainstorm a study sprint highlight",
            "Capture a focused work session with voiceover insights and real-time metrics overlay.",
            "YouTube",
            "Brainstorm",
            "High energy",
            "Productivity partners",
            "study,focus,vlog");

        var task = new AiTaskSuggestion(
            "Draft loose outline",
            "Writing",
            "Pending",
            idea.Title,
            null,
            "List beats + overlay ideas");

        return new AiAssistantResult(
            "Here's a sample brainstorm to unblock you.",
            new[] { idea },
            new[] { task });
    }
}

public record AiIdeaSuggestion(
    string Title,
    string Summary,
    string Channel,
    string Stage,
    string? EnergyLevel,
    string? SponsorFit,
    string? Tags);

public record AiTaskSuggestion(
    string Title,
    string Type,
    string Status,
    string? RelatedIdea,
    string? Due,
    string? Notes);

file sealed record AssistantPayload
{
    [JsonPropertyName("reply")]
    public string? Reply { get; init; }

    [JsonPropertyName("ideas")]
    public List<AssistantIdeaPayload>? Ideas { get; init; }

    [JsonPropertyName("tasks")]
    public List<AssistantTaskPayload>? Tasks { get; init; }
}

file sealed record AssistantIdeaPayload
{
    public string? Title { get; init; }
    public string? Summary { get; init; }
    public string? Channel { get; init; }
    public string? Stage { get; init; }
    public string? EnergyLevel { get; init; }
    public string? SponsorFit { get; init; }
    public string? Tags { get; init; }
}

file sealed record AssistantTaskPayload
{
    public string? Title { get; init; }
    public string? Type { get; init; }
    public string? Status { get; init; }
    public string? RelatedIdea { get; init; }
    public string? Due { get; init; }
    public string? Notes { get; init; }
}

file static class AiSerialization
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };
}

file sealed record OpenAiResponse
{
    public List<OpenAiChoice>? Choices { get; init; }
}

file sealed record OpenAiChoice
{
    public OpenAiMessage? Message { get; init; }
}

file sealed record OpenAiMessage
{
    public string? Content { get; init; }
}
