using AssignmentWebApp.Models;

namespace AssignmentWebApp.Services;

public class AssignmentService
{
    private readonly HttpClient _httpClient;
    private const string SheetUrl = "https://docs.google.com/spreadsheets/d/e/2PACX-1vTkCAEHW8mh0weeG8FEp6Ol62C510xlqqBciL8ZSMLCirX1ao7RAdtPSRjDASKf9WzirNoJSaKqcRy2/pub?gid=0&single=true&output=csv";

    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private List<Assignment>? _cachedAssignments;
    private DateOnly? _lastFetchDate;

    public AssignmentService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<Assignment>> GetAssignmentsAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (_cachedAssignments is not null && _lastFetchDate == today)
        {
            return _cachedAssignments;
        }

        await _refreshLock.WaitAsync();
        try
        {
            if (_cachedAssignments is not null && _lastFetchDate == today)
            {
                return _cachedAssignments;
            }

            var csv = await _httpClient.GetStringAsync(SheetUrl);
            var assignments = csv
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Skip(1)
                .Select(line => line.Split(','))
                .Select(cols => new Assignment
                {
                    Date = GetColumnValue(cols, 0),
                    Name = GetColumnValue(cols, 1),
                    DueTime = GetColumnValue(cols, 2),
                    Source = AssignmentSource.GoogleSheet,
                    Description = GetColumnValue(cols, 3),
                    Link = GetColumnValue(cols, 4),
                    Location = GetColumnValue(cols, 5)
                })
                .ToList();

            _cachedAssignments = assignments;
            _lastFetchDate = today;

            return assignments;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private static string GetColumnValue(string[] columns, int index)
    {
        return index < columns.Length
            ? columns[index].Trim()
            : string.Empty;
    }
}
