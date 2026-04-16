using AssignmentWebApp.Components;
using AssignmentWebApp.Data;
using AssignmentWebApp.Models;
using AssignmentWebApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
const string BoardStateCookieName = BoardStateDefaults.CookieName;
var fallbackBaseUri = builder.Configuration["App:BaseUrl"] ?? "http://localhost:5183";

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<AssignmentWebApp.Services.AssignmentService>();
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=App_Data/app.db";
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
builder.Services.Configure<CanvasOptions>(builder.Configuration.GetSection("Canvas"));
builder.Services.Configure<AiOptions>(builder.Configuration.GetSection("AI"));
builder.Services.AddScoped(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    var client = factory.CreateClient();
    var httpContext = sp.GetService<IHttpContextAccessor>()?.HttpContext;
    if (httpContext is not null)
    {
        var baseUri = new UriBuilder(httpContext.Request.Scheme, httpContext.Request.Host.Host, httpContext.Request.Host.Port ?? (httpContext.Request.Scheme == "https" ? 443 : 80));
        client.BaseAddress = baseUri.Uri;
    }
    else if (client.BaseAddress is null)
    {
        client.BaseAddress = new Uri(fallbackBaseUri);
    }
    return client;
});
builder.Services.AddHttpClient<CanvasService>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<CanvasOptions>>().Value;

    if (!string.IsNullOrWhiteSpace(options.BaseUrl))
    {
        client.BaseAddress = new Uri(options.BaseUrl);
    }
});
builder.Services.AddHttpClient<CanvasCalendarService>();
builder.Services.AddScoped<IBoardStateStore, EfBoardStateStore>();
builder.Services.AddHttpClient<OpenAiAssistantClient>();
builder.Services.AddScoped<IAiAssistantClient>(sp => sp.GetRequiredService<OpenAiAssistantClient>());
builder.Services.AddScoped<IContentBrainstormService, ContentBrainstormService>();


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.Use(async (context, next) =>
{
    if (context.Request.Cookies.TryGetValue(BoardStateCookieName, out var existing) && !string.IsNullOrWhiteSpace(existing))
    {
        context.Items[BoardStateCookieName] = existing;
    }
    else
    {
        var newId = Guid.NewGuid().ToString("N");
        context.Items[BoardStateCookieName] = newId;
        context.Response.Cookies.Append(BoardStateCookieName, newId, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            HttpOnly = false,
            Secure = context.Request.IsHttps,
            SameSite = SameSiteMode.Lax
        });
    }
    await next();
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapGet("/api/boardstate/{userId}", async (string userId, IBoardStateStore store, CancellationToken token) =>
{
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.BadRequest();
    }

    var state = await store.GetAsync(userId, token) ?? new BoardStateDto();
    return Results.Ok(state);
});

app.MapPut("/api/boardstate/{userId}", async (string userId, BoardStateDto dto, IBoardStateStore store, CancellationToken token) =>
{
    if (string.IsNullOrWhiteSpace(userId))
    {
        return Results.BadRequest();
    }

    await store.SaveAsync(userId, dto, token);
    return Results.NoContent();
});

app.MapGet("/api/personas", () => Results.Ok(PersonaCatalog.GetAll()));

app.MapGet("/api/content/ideas", async (AppDbContext db, CancellationToken token) =>
{
    var items = await db.ContentIdeas
        .OrderByDescending(i => i.CreatedAt)
        .AsNoTracking()
        .ToListAsync(token);

    return Results.Ok(items.Select(IdeaSummaryDto.FromEntity));
});

app.MapGet("/api/content/tasks", async (AppDbContext db, CancellationToken token) =>
{
    var tasks = await db.ProductionTasks
        .OrderBy(t => t.Due ?? DateTime.MaxValue)
        .AsNoTracking()
        .ToListAsync(token);

    return Results.Ok(tasks.Select(ProductionTaskDto.FromEntity));
});

app.MapPost("/api/content/ideas", async (CreateIdeaRequest dto, AppDbContext db, CancellationToken token) =>
{
    if (string.IsNullOrWhiteSpace(dto.Title))
    {
        return Results.BadRequest("Title is required");
    }

    var entity = new ContentIdea
    {
        Title = dto.Title.Trim(),
        Channel = string.IsNullOrWhiteSpace(dto.Channel) ? "YouTube" : dto.Channel.Trim(),
        Stage = string.IsNullOrWhiteSpace(dto.Stage) ? "Brainstorm" : dto.Stage.Trim(),
        Summary = dto.Summary,
        EnergyLevel = dto.EnergyLevel,
        SponsorFit = dto.SponsorFit,
        Tags = dto.Tags,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    db.ContentIdeas.Add(entity);
    await db.SaveChangesAsync(token);
    return Results.Created($"/api/content/ideas/{entity.Id}", IdeaSummaryDto.FromEntity(entity));
});

app.MapPost("/api/brainstorm", async (BrainstormRequestDto dto, IContentBrainstormService service, CancellationToken token) =>
{
    if (string.IsNullOrWhiteSpace(dto.Prompt))
    {
        return Results.BadRequest("Prompt is required");
    }

    var response = await service.HandleAsync(dto, token);
    return Results.Ok(response);
});

app.MapGet("/api/ticket-users", async (AppDbContext db, CancellationToken token) =>
{
    var users = await db.TicketUsers
        .OrderBy(u => u.Username)
        .AsNoTracking()
        .ToListAsync(token);

    return Results.Ok(users.Select(TicketUserDto.FromEntity));
});

app.MapPost("/api/ticket-users", async (CreateTicketUserRequest dto, AppDbContext db, CancellationToken token) =>
{
    if (string.IsNullOrWhiteSpace(dto.Username))
    {
        return Results.BadRequest("Username is required");
    }

    if (string.IsNullOrWhiteSpace(dto.Color) || !System.Text.RegularExpressions.Regex.IsMatch(dto.Color, "^#[0-9A-Fa-f]{6}$"))
    {
        return Results.BadRequest("A valid hex color is required");
    }

    if (await db.TicketUsers.AnyAsync(u => u.Username == dto.Username, token))
    {
        return Results.BadRequest("Username already exists");
    }

    var user = new TicketUser
    {
        Username = dto.Username.Trim(),
        Color = dto.Color.ToUpperInvariant()
    };

    db.TicketUsers.Add(user);
    await db.SaveChangesAsync(token);
    return Results.Created($"/api/ticket-users/{user.Id}", TicketUserDto.FromEntity(user));
});

app.MapGet("/api/tickets", async (AppDbContext db, TicketStatus? status, TicketPriority? priority, int? assigneeId, CancellationToken token) =>
{
    var query = db.Tickets.Include(t => t.AssignedTo).AsQueryable();

    if (status.HasValue)
    {
        query = query.Where(t => t.Status == status.Value);
    }

    if (priority.HasValue)
    {
        query = query.Where(t => t.Priority == priority.Value);
    }

    if (assigneeId.HasValue)
    {
        query = query.Where(t => t.AssignedToUserId == assigneeId.Value);
    }

    var tickets = await query
        .OrderBy(t => t.Status)
        .ThenByDescending(t => t.Priority)
        .ThenByDescending(t => t.CreatedAt)
        .AsNoTracking()
        .ToListAsync(token);

    return Results.Ok(tickets.Select(TicketDto.FromEntity));
});

app.MapGet("/api/tickets/{id}", async (int id, int? userId, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.AssignedTo)
        .Include(t => t.Comments).ThenInclude(c => c.Replies).ThenInclude(r => r.Mentions)
        .Include(t => t.Comments).ThenInclude(c => c.Mentions)
        .Include(t => t.Activities)
        .Include(t => t.Watches).ThenInclude(w => w.User)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(TicketDetailDto.FromEntity(ticket, userId));
});

app.MapPost("/api/tickets", async (CreateTicketRequest dto, AppDbContext db, CancellationToken token) =>
{
    if (string.IsNullOrWhiteSpace(dto.Title))
    {
        return Results.BadRequest("Title is required");
    }

    var maxTicketNumber = await db.Tickets.MaxAsync(t => (int?)t.TicketNumber, token) ?? 0;

    var ticket = new Ticket
    {
        TicketNumber = maxTicketNumber + 1,
        Title = dto.Title.Trim(),
        Description = dto.Description?.Trim(),
        Priority = dto.Priority,
        Status = dto.Status,
        AssignedToUserId = dto.AssignedToUserId,
        CreatedBy = string.IsNullOrWhiteSpace(dto.CreatedBy) ? "Unknown" : dto.CreatedBy.Trim(),
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    db.Tickets.Add(ticket);
    await db.SaveChangesAsync(token);

    ticket.AssignedTo = ticket.AssignedToUserId.HasValue
        ? await db.TicketUsers.FindAsync(new object[] { ticket.AssignedToUserId.Value }, token)
        : null;

    var creatorUser = await db.TicketUsers.FirstOrDefaultAsync(u => u.Username == ticket.CreatedBy, token);

    if (creatorUser is not null)
    {
        var creatorWatch = new TicketWatch
        {
            TicketId = ticket.Id,
            UserId = creatorUser.Id,
            CreatedAt = DateTime.UtcNow
        };
        db.TicketWatches.Add(creatorWatch);
    }

    if (ticket.AssignedToUserId.HasValue && ticket.AssignedTo is not null)
    {
        var assigneeWatch = new TicketWatch
        {
            TicketId = ticket.Id,
            UserId = ticket.AssignedToUserId.Value,
            CreatedAt = DateTime.UtcNow
        };
        db.TicketWatches.Add(assigneeWatch);

        var activity = new TicketActivity
        {
            TicketId = ticket.Id,
            ActorUsername = ticket.CreatedBy,
            Action = "assigned to",
            NewValue = ticket.AssignedTo.Username,
            CreatedAt = DateTime.UtcNow
        };
        db.TicketActivities.Add(activity);
    }

    var createActivity = new TicketActivity
    {
        TicketId = ticket.Id,
        ActorUsername = ticket.CreatedBy,
        Action = "created this ticket",
        CreatedAt = DateTime.UtcNow
    };
    db.TicketActivities.Add(createActivity);

    await db.SaveChangesAsync(token);

    return Results.Created($"/api/tickets/{ticket.Id}", TicketDto.FromEntity(ticket));
});

app.MapPut("/api/tickets/{id}", async (int id, UpdateTicketRequest dto, string? actorUsername, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.AssignedTo)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    actorUsername ??= "Someone";

    if (!string.IsNullOrWhiteSpace(dto.Title) && dto.Title != ticket.Title)
    {
        var activity = new TicketActivity
        {
            TicketId = ticket.Id,
            ActorUsername = actorUsername,
            Action = "changed title",
            OldValue = ticket.Title,
            NewValue = dto.Title.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        db.TicketActivities.Add(activity);
        ticket.Title = dto.Title.Trim();
    }

    if (dto.Description is not null)
    {
        var newDesc = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        if (newDesc != ticket.Description)
        {
            var activity = new TicketActivity
            {
                TicketId = ticket.Id,
                ActorUsername = actorUsername,
                Action = "updated description",
                CreatedAt = DateTime.UtcNow
            };
            db.TicketActivities.Add(activity);
            ticket.Description = newDesc;
        }
    }

    if (dto.Priority.HasValue && dto.Priority.Value != ticket.Priority)
    {
        var activity = new TicketActivity
        {
            TicketId = ticket.Id,
            ActorUsername = actorUsername,
            Action = "changed priority",
            OldValue = ticket.Priority.ToString(),
            NewValue = dto.Priority.Value.ToString(),
            CreatedAt = DateTime.UtcNow
        };
        db.TicketActivities.Add(activity);
        ticket.Priority = dto.Priority.Value;

        await NotifyWatchers(ticket, actorUsername, $"changed priority to {dto.Priority.Value}", "priority_change", db, token);
    }

    if (dto.Status.HasValue && dto.Status.Value != ticket.Status)
    {
        var activity = new TicketActivity
        {
            TicketId = ticket.Id,
            ActorUsername = actorUsername,
            Action = "moved to",
            OldValue = ticket.Status.ToString(),
            NewValue = dto.Status.Value.ToString(),
            CreatedAt = DateTime.UtcNow
        };
        db.TicketActivities.Add(activity);
        ticket.Status = dto.Status.Value;

        await NotifyWatchers(ticket, actorUsername, $"moved to {dto.Status.Value}", "status_change", db, token);
    }

    if (dto.AssignedToUserId.HasValue || dto.AssignedToUserId == 0)
    {
        var newAssigneeId = dto.AssignedToUserId == 0 ? null : dto.AssignedToUserId;
        if (newAssigneeId != ticket.AssignedToUserId)
        {
            string? oldAssigneeName = ticket.AssignedTo?.Username;
            string? newAssigneeName = null;

            if (newAssigneeId.HasValue)
            {
                var newAssignee = await db.TicketUsers.FindAsync(new object[] { newAssigneeId.Value }, token);
                newAssigneeName = newAssignee?.Username;

                var existingWatch = await db.TicketWatches.FirstOrDefaultAsync(w => w.TicketId == ticket.Id && w.UserId == newAssigneeId.Value, token);
                if (existingWatch is null)
                {
                    db.TicketWatches.Add(new TicketWatch
                    {
                        TicketId = ticket.Id,
                        UserId = newAssigneeId.Value,
                        CreatedAt = DateTime.UtcNow
                    });

                    if (newAssignee is not null)
                    {
                        db.Notifications.Add(new Notification
                        {
                            Username = newAssignee.Username,
                            Title = $"You were assigned to {ticket.TicketNumberFormatted}",
                            Body = ticket.Title,
                            Type = "assignment",
                            TicketId = ticket.Id,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }
            }

            var activity = new TicketActivity
            {
                TicketId = ticket.Id,
                ActorUsername = actorUsername,
                Action = newAssigneeId.HasValue ? "assigned to" : "unassigned",
                OldValue = oldAssigneeName,
                NewValue = newAssigneeName,
                CreatedAt = DateTime.UtcNow
            };
            db.TicketActivities.Add(activity);

            ticket.AssignedToUserId = newAssigneeId;
            ticket.AssignedTo = newAssigneeId.HasValue
                ? await db.TicketUsers.FindAsync(new object[] { newAssigneeId.Value }, token)
                : null;
        }
    }

    ticket.UpdatedAt = DateTime.UtcNow;
    await db.SaveChangesAsync(token);

    return Results.Ok(TicketDto.FromEntity(ticket));
});

app.MapGet("/api/tickets/{id}/comments", async (int id, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.Comments).ThenInclude(c => c.Replies).ThenInclude(r => r.Mentions)
        .Include(t => t.Comments).ThenInclude(c => c.Mentions)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    var topLevelComments = ticket.Comments
        .Where(c => c.ParentCommentId == null)
        .OrderBy(c => c.CreatedAt)
        .Select(c => TicketCommentDto.FromEntity(c))
        .ToList();

    return Results.Ok(topLevelComments);
});

app.MapPost("/api/tickets/{id}/comments", async (int id, CreateCommentRequest dto, string? authorUsername, string? authorColor, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.Watches)
        .Include(t => t.AssignedTo)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    if (string.IsNullOrWhiteSpace(dto.Content))
    {
        return Results.BadRequest("Comment content is required");
    }

    authorUsername ??= "Anonymous";
    authorColor ??= "#94a3b8";

    var comment = new TicketComment
    {
        TicketId = id,
        AuthorUsername = authorUsername,
        AuthorColor = authorColor,
        Content = dto.Content.Trim(),
        ParentCommentId = dto.ParentCommentId,
        CreatedAt = DateTime.UtcNow
    };

    db.TicketComments.Add(comment);

    var mentionPattern = new System.Text.RegularExpressions.Regex(@"@(\w+)");
    var mentions = mentionPattern.Matches(dto.Content);

    foreach (System.Text.RegularExpressions.Match match in mentions)
    {
        var mentionedUsername = match.Groups[1].Value;
        var userExists = await db.TicketUsers.AnyAsync(u => u.Username == mentionedUsername, token);
        if (userExists)
        {
            db.Mentions.Add(new Mention
            {
                CommentId = comment.Id,
                MentionedUsername = mentionedUsername
            });

            db.Notifications.Add(new Notification
            {
                Username = mentionedUsername,
                Title = $"You were mentioned on {ticket.TicketNumberFormatted}",
                Body = $"{authorUsername}: {dto.Content.Trim().Substring(0, Math.Min(100, dto.Content.Trim().Length))}",
                Type = "mention",
                TicketId = ticket.Id,
                CommentId = comment.Id,
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    var activity = new TicketActivity
    {
        TicketId = ticket.Id,
        ActorUsername = authorUsername,
        Action = "commented",
        CreatedAt = DateTime.UtcNow
    };
    db.TicketActivities.Add(activity);

    await NotifyWatchers(ticket, authorUsername, "added a comment", "comment", db, token);

    await db.SaveChangesAsync(token);

    comment.Replies = new List<TicketComment>();
    comment.Mentions = new List<Mention>();

    return Results.Created($"/api/tickets/{id}/comments/{comment.Id}", TicketCommentDto.FromEntity(comment));
});

app.MapDelete("/api/tickets/{id}/comments/{commentId}", async (int id, int commentId, int? deletingUserId, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.Comments)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    var comment = ticket.Comments.FirstOrDefault(c => c.Id == commentId);
    if (comment is null)
    {
        return Results.NotFound();
    }

    bool isCreatorOrAssignee = false;
    if (deletingUserId.HasValue)
    {
        isCreatorOrAssignee = deletingUserId.Value == ticket.AssignedToUserId;
    }

    if (!isCreatorOrAssignee && !string.Equals(comment.AuthorUsername, ticket.CreatedBy, StringComparison.OrdinalIgnoreCase))
    {
        return Results.Forbid();
    }

    db.TicketComments.Remove(comment);
    await db.SaveChangesAsync(token);

    return Results.NoContent();
});

app.MapGet("/api/tickets/{id}/activity", async (int id, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.Activities)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    var activities = ticket.Activities
        .OrderByDescending(a => a.CreatedAt)
        .Select(TicketActivityDto.FromEntity)
        .ToList();

    return Results.Ok(activities);
});

app.MapGet("/api/tickets/{id}/watchers", async (int id, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.Watches).ThenInclude(w => w.User)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    var watchers = ticket.Watches
        .Select(TicketWatchDto.FromEntity)
        .ToList();

    return Results.Ok(watchers);
});

app.MapPost("/api/tickets/{id}/watch", async (int id, int userId, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.Watches)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    var user = await db.TicketUsers.FindAsync(new object[] { userId }, token);
    if (user is null)
    {
        return Results.BadRequest("User not found");
    }

    var existingWatch = ticket.Watches.FirstOrDefault(w => w.UserId == userId);
    if (existingWatch is not null)
    {
        return Results.Ok(TicketWatchDto.FromEntity(existingWatch));
    }

    var watch = new TicketWatch
    {
        TicketId = ticket.Id,
        UserId = userId,
        CreatedAt = DateTime.UtcNow
    };

    db.TicketWatches.Add(watch);

    var activity = new TicketActivity
    {
        TicketId = ticket.Id,
        ActorUsername = user.Username,
        Action = "started watching",
        CreatedAt = DateTime.UtcNow
    };
    db.TicketActivities.Add(activity);

    await db.SaveChangesAsync(token);

    watch.User = user;
    return Results.Created($"/api/tickets/{id}/watch", TicketWatchDto.FromEntity(watch));
});

app.MapDelete("/api/tickets/{id}/watch", async (int id, int userId, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets
        .Include(t => t.Watches).ThenInclude(w => w.User)
        .FirstOrDefaultAsync(t => t.Id == id, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    var watch = ticket.Watches.FirstOrDefault(w => w.UserId == userId);
    if (watch is null)
    {
        return Results.NotFound();
    }

    var actorUsername = watch.User.Username;

    db.TicketWatches.Remove(watch);

    var activity = new TicketActivity
    {
        TicketId = ticket.Id,
        ActorUsername = actorUsername,
        Action = "stopped watching",
        CreatedAt = DateTime.UtcNow
    };
    db.TicketActivities.Add(activity);

    await db.SaveChangesAsync(token);

    return Results.NoContent();
});

app.MapGet("/api/notifications", async (string? username, AppDbContext db, CancellationToken token) =>
{
    if (string.IsNullOrWhiteSpace(username))
    {
        return Results.BadRequest("Username is required");
    }

    var notifications = await db.Notifications
        .Where(n => n.Username == username)
        .OrderByDescending(n => n.CreatedAt)
        .Take(50)
        .ToListAsync(token);

    var ticketNumbers = notifications
        .Where(n => n.TicketId.HasValue)
        .Select(n => n.TicketId!.Value)
        .Distinct()
        .ToList();

    var ticketNumMap = await db.Tickets
        .Where(t => ticketNumbers.Contains(t.Id))
        .ToDictionaryAsync(t => t.Id, t => t.TicketNumberFormatted, token);

    var dtos = notifications
        .Select(n => NotificationDto.FromEntity(n, ticketNumMap.GetValueOrDefault(n.TicketId ?? 0)))
        .ToList();

    return Results.Ok(dtos);
});

app.MapPut("/api/notifications/{id}/read", async (int id, AppDbContext db, CancellationToken token) =>
{
    var notification = await db.Notifications.FindAsync(new object[] { id }, token);
    if (notification is null)
    {
        return Results.NotFound();
    }

    notification.IsRead = true;
    await db.SaveChangesAsync(token);

    return Results.NoContent();
});

app.MapPut("/api/notifications/read-all", async (string? username, AppDbContext db, CancellationToken token) =>
{
    if (string.IsNullOrWhiteSpace(username))
    {
        return Results.BadRequest("Username is required");
    }

    await db.Notifications
        .Where(n => n.Username == username && !n.IsRead)
        .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), token);

    return Results.NoContent();
});

async Task NotifyWatchers(Ticket ticket, string actorUsername, string action, string notificationType, AppDbContext db, CancellationToken token)
{
    var watchersToNotify = ticket.Watches
        .Where(w => w.User.Username != actorUsername)
        .ToList();

    foreach (var watcher in watchersToNotify)
    {
        db.Notifications.Add(new Notification
        {
            Username = watcher.User.Username,
            Title = $"{actorUsername} {action} on {ticket.TicketNumberFormatted}",
            Body = ticket.Title,
            Type = notificationType,
            TicketId = ticket.Id,
            CreatedAt = DateTime.UtcNow
        });
    }
}

app.MapDelete("/api/tickets/{id}", async (int id, AppDbContext db, CancellationToken token) =>
{
    var ticket = await db.Tickets.FindAsync(new object[] { id }, token);

    if (ticket is null)
    {
        return Results.NotFound();
    }

    db.Tickets.Remove(ticket);
    await db.SaveChangesAsync(token);

    return Results.NoContent();
});

app.Run();
