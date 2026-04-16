using System.Text.Json;
using AssignmentWebApp.Data;
using AssignmentWebApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWebApp.Services;

public class EfBoardStateStore : IBoardStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly AppDbContext _db;

    public EfBoardStateStore(AppDbContext db)
    {
        _db = db;
    }

    public async Task<BoardStateDto?> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var entity = await _db.BoardStates.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        return entity is null
            ? null
            : Deserialize(entity);
    }

    public async Task SaveAsync(string userId, BoardStateDto state, CancellationToken cancellationToken = default)
    {
        var entity = await _db.BoardStates.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (entity is null)
        {
            entity = new BoardState { UserId = userId };
            _db.BoardStates.Add(entity);
        }

        entity.CompletedJson = JsonSerializer.Serialize(state.CompletedKeys ?? new HashSet<string>(), JsonOptions);
        entity.NotesJson = JsonSerializer.Serialize(state.Notes ?? new Dictionary<string, string>(), JsonOptions);
        entity.CollapsedJson = JsonSerializer.Serialize(state.CollapsedColumns ?? new HashSet<string>(), JsonOptions);
        entity.IsCompactColumns = state.IsCompactColumns;

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static BoardStateDto Deserialize(BoardState entity)
    {
        var completed = JsonSerializer.Deserialize<HashSet<string>>(entity.CompletedJson, JsonOptions) ?? new();
        var notes = JsonSerializer.Deserialize<Dictionary<string, string>>(entity.NotesJson, JsonOptions) ?? new();
        var collapsed = JsonSerializer.Deserialize<HashSet<string>>(entity.CollapsedJson, JsonOptions) ?? new();

        return new BoardStateDto
        {
            CompletedKeys = completed,
            Notes = notes,
            CollapsedColumns = collapsed,
            IsCompactColumns = entity.IsCompactColumns
        };
    }
}
