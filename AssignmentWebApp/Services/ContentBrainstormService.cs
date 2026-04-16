using System.Text;
using AssignmentWebApp.Data;
using AssignmentWebApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWebApp.Services;

public interface IContentBrainstormService
{
    Task<BrainstormResponseDto> HandleAsync(BrainstormRequestDto request, CancellationToken token);
}

public sealed class ContentBrainstormService : IContentBrainstormService
{
    private readonly IAiAssistantClient _aiClient;
    private readonly AppDbContext _dbContext;

    public ContentBrainstormService(IAiAssistantClient aiClient, AppDbContext dbContext)
    {
        _aiClient = aiClient;
        _dbContext = dbContext;
    }

    public async Task<BrainstormResponseDto> HandleAsync(BrainstormRequestDto request, CancellationToken token)
    {
        var persona = PersonaCatalog.GetById(request.PersonaId) ?? PersonaCatalog.GetAll().First();
        var existing = await _dbContext.ContentIdeas
            .OrderByDescending(i => i.CreatedAt)
            .Take(10)
            .AsNoTracking()
            .ToListAsync(token);

        var prompt = BuildPrompt(request, persona, existing);
        var aiResult = await _aiClient.GenerateAsync(new AiAssistantRequest(persona, prompt, request.Mode ?? "brainstorm", existing), token);

        var createdIdeas = new List<ContentIdea>();
        foreach (var suggestion in aiResult.Ideas)
        {
            var idea = new ContentIdea
            {
                Title = suggestion.Title,
                Summary = suggestion.Summary,
                Channel = suggestion.Channel,
                Stage = suggestion.Stage,
                PersonaOrigin = persona.Id,
                EnergyLevel = suggestion.EnergyLevel,
                SponsorFit = suggestion.SponsorFit,
                Tags = suggestion.Tags,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _dbContext.ContentIdeas.Add(idea);
            createdIdeas.Add(idea);
        }

        await _dbContext.SaveChangesAsync(token);

        var createdTasks = new List<ProductionTask>();
        if (createdIdeas.Any() && aiResult.Tasks.Count > 0)
        {
            foreach (var taskSuggestion in aiResult.Tasks)
            {
                var idea = FindIdeaForTask(taskSuggestion, createdIdeas);
                if (idea is null)
                {
                    continue;
                }

                var task = new ProductionTask
                {
                    IdeaId = idea.Id,
                    Type = taskSuggestion.Type,
                    Status = taskSuggestion.Status,
                    Summary = taskSuggestion.Notes,
                    Due = TryParseDate(taskSuggestion.Due)
                };

                _dbContext.ProductionTasks.Add(task);
                createdTasks.Add(task);
            }

            if (createdTasks.Count > 0)
            {
                await _dbContext.SaveChangesAsync(token);
            }
        }

        if (createdIdeas.Count > 0)
        {
            _dbContext.IdeaNotes.Add(new IdeaNote
            {
                IdeaId = createdIdeas.First().Id,
                Persona = persona.Id,
                Role = "assistant",
                Message = aiResult.Reply,
                CreatedAt = DateTime.UtcNow
            });
            await _dbContext.SaveChangesAsync(token);
        }

        return new BrainstormResponseDto
        {
            Persona = persona,
            Reply = aiResult.Reply,
            Ideas = createdIdeas.Select(IdeaSummaryDto.FromEntity).ToList(),
            Tasks = createdTasks.Select(ProductionTaskDto.FromEntity).ToList()
        };
    }

    private static ContentIdea? FindIdeaForTask(AiTaskSuggestion suggestion, List<ContentIdea> createdIdeas)
    {
        if (!string.IsNullOrWhiteSpace(suggestion.RelatedIdea))
        {
            var match = createdIdeas.FirstOrDefault(i => i.Title.Contains(suggestion.RelatedIdea!, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        return createdIdeas.FirstOrDefault();
    }

    private static string BuildPrompt(BrainstormRequestDto request, PersonaProfile persona, IReadOnlyCollection<ContentIdea> backlog)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"You are {persona.Name} helping plan content.");
        sb.AppendLine($"User brief: {request.Prompt}");
        if (backlog.Count > 0)
        {
            sb.AppendLine("Recent ideas:");
            foreach (var idea in backlog)
            {
                sb.Append("- ").Append(idea.Title).Append(" (stage: ").Append(idea.Stage).AppendLine(")");
            }
        }
        sb.AppendLine("Return JSON with reply, ideas, tasks.");
        return sb.ToString();
    }

    private static DateTime? TryParseDate(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        if (DateTime.TryParse(input, out var date))
        {
            return date;
        }

        return null;
    }
}
