using System.Globalization;
using System.IO;
using AssignmentWebApp.Models;
using Microsoft.Extensions.Options;

namespace AssignmentWebApp.Services;

public class CanvasCalendarService
{
    private static readonly string[] DateFormats =
    {
        "yyyyMMdd'T'HHmmss'Z'",
        "yyyyMMdd'T'HHmmss",
        "yyyyMMdd"
    };

    private readonly HttpClient _httpClient;
    private readonly CanvasOptions _options;

    public CanvasCalendarService(HttpClient httpClient, IOptions<CanvasOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<List<Assignment>> GetAssignmentsFromCalendarAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.CalendarFeedUrl))
        {
            return [];
        }

        try
        {
            var icsContent = await _httpClient.GetStringAsync(_options.CalendarFeedUrl, cancellationToken);
            var events = ParseEvents(icsContent);
            return events
                .Select(ToAssignment)
                .Where(a => a is not null)
                .Cast<Assignment>()
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    private static Assignment? ToAssignment(IcsEvent e)
    {
        if (string.IsNullOrWhiteSpace(e.Summary))
        {
            return null;
        }

        var due = ParseDate(e.Start ?? e.End);
        var dateText = due?.ToString("yyyy-MM-dd") ?? string.Empty;
        var timeText = due?.ToString("h:mm tt", CultureInfo.InvariantCulture) ?? string.Empty;

        return new Assignment
        {
            Name = e.Summary,
            Date = dateText,
            DueTime = timeText,
            Source = AssignmentSource.CanvasCalendar,
            Description = e.Description ?? string.Empty,
            Link = e.Url ?? string.Empty,
            Location = e.Location ?? string.Empty
        };
    }

    private static List<IcsEvent> ParseEvents(string content)
    {
        var events = new List<IcsEvent>();
        Dictionary<string, string>? current = null;

        foreach (var rawLine in Unfold(content))
        {
            var line = rawLine.Trim();

            if (line.Equals("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                continue;
            }

            if (line.Equals("END:VEVENT", StringComparison.OrdinalIgnoreCase))
            {
                if (current is not null)
                {
                    events.Add(IcsEvent.FromDictionary(current));
                }

                current = null;
                continue;
            }

            if (current is null)
            {
                continue;
            }

            var separatorIndex = line.IndexOf(':');
            if (separatorIndex < 0)
            {
                continue;
            }

            var keyPart = line[..separatorIndex];
            var valuePart = line[(separatorIndex + 1)..];

            var key = keyPart.Split(';')[0];
            current[key] = NormalizeValue(valuePart);
        }

        return events;
    }

    private static IEnumerable<string> Unfold(string content)
    {
        using var reader = new StringReader(content);
        string? buffered = null;
        string? line;

        while ((line = reader.ReadLine()) is not null)
        {
            if (line.StartsWith(' ') || line.StartsWith('\t'))
            {
                buffered += line[1..];
                continue;
            }

            if (buffered is not null)
            {
                yield return buffered;
            }

            buffered = line;
        }

        if (buffered is not null)
        {
            yield return buffered;
        }
    }

    private static string NormalizeValue(string value)
    {
        return value
            .Replace("\\n", "\n", StringComparison.Ordinal)
            .Replace("\\,", ",", StringComparison.Ordinal)
            .Replace("\\;", ";", StringComparison.Ordinal)
            .Replace("\\\\", "\\", StringComparison.Ordinal);
    }

    private static DateTime? ParseDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (DateTime.TryParseExact(raw, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
        {
            return parsed;
        }

        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out parsed))
        {
            return parsed;
        }

        return null;
    }

    private record IcsEvent(string? Summary, string? Description, string? Start, string? End, string? Url, string? Location)
    {
        public static IcsEvent FromDictionary(IDictionary<string, string> values)
        {
            values.TryGetValue("SUMMARY", out var summary);
            values.TryGetValue("DESCRIPTION", out var description);
            values.TryGetValue("DTSTART", out var start);
            values.TryGetValue("DTEND", out var end);
            values.TryGetValue("URL", out var url);
            values.TryGetValue("LOCATION", out var location);

            return new IcsEvent(summary, description, start, end, url, location);
        }
    }
}
