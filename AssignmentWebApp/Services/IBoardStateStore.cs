using AssignmentWebApp.Models;

namespace AssignmentWebApp.Services;

public interface IBoardStateStore
{
    Task<BoardStateDto?> GetAsync(string userId, CancellationToken cancellationToken = default);
    Task SaveAsync(string userId, BoardStateDto state, CancellationToken cancellationToken = default);
}
