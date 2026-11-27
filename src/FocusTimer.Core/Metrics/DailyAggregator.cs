using FocusTimer.Core.Models;
using FocusTimer.Core.Rules;

namespace FocusTimer.Core.Metrics;

public static class DailyAggregator
{
    public static DayMetrics Aggregate(
        DateOnly day,
        IReadOnlyList<UsageInterval> intervals,
        IReadOnlyList<BlockEvent> blockEvents,
        IReadOnlyList<Session> sessions,
        IReadOnlyList<AppRule> rules)
    {
        var monitored = TimeSpan.Zero;
        var focus = TimeSpan.Zero;
        var breakTime = TimeSpan.Zero;
        var distracting = TimeSpan.Zero;
        var byApp = new Dictionary<string, TimeSpan>(StringComparer.OrdinalIgnoreCase);

        foreach (var interval in intervals)
        {
            if (interval.EndedAt is null || interval.EndedAt <= interval.StartedAt)
            {
                continue;
            }

            foreach (var piece in SplitByLocalDay(interval.StartedAt, interval.EndedAt.Value))
            {
                if (piece.Day != day)
                {
                    continue;
                }

                var duration = piece.End - piece.Start;
                monitored += duration;
                if (interval.Kind == SessionKind.Focus)
                {
                    focus += duration;
                }
                else
                {
                    breakTime += duration;
                }

                if (DistractionRuleMatcher.Match(rules, interval.ProcessName, interval.WindowTitle) is not null)
                {
                    distracting += duration;
                }

                byApp.TryGetValue(interval.ProcessName, out var existing);
                byApp[interval.ProcessName] = existing + duration;
            }
        }

        var interceptions = blockEvents.Count(e => DateOnly.FromDateTime(e.OccurredAt.LocalDateTime) == day);
        var completed = sessions.Count(s => s.Kind == SessionKind.Focus
            && s.Status == SessionStatus.Completed
            && s.EndedAt is not null
            && DateOnly.FromDateTime(s.EndedAt.Value.LocalDateTime) == day);

        var topApps = byApp
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => new AppTime(
                pair.Key,
                pair.Value,
                monitored > TimeSpan.Zero ? pair.Value.TotalSeconds / monitored.TotalSeconds : 0))
            .ToList();

        return new DayMetrics(day, monitored, focus, breakTime, distracting, interceptions, completed, topApps);
    }

    private static IEnumerable<(DateOnly Day, DateTimeOffset Start, DateTimeOffset End)> SplitByLocalDay(
        DateTimeOffset start,
        DateTimeOffset end)
    {
        var cursor = start;
        while (cursor < end)
        {
            var localDay = DateOnly.FromDateTime(cursor.LocalDateTime);
            var nextMidnight = localDay.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            var offset = TimeZoneInfo.Local.GetUtcOffset(nextMidnight);
            var boundary = new DateTimeOffset(nextMidnight, offset);
            var pieceEnd = boundary < end ? boundary : end;

            if (pieceEnd <= cursor)
            {
                cursor = cursor.AddMinutes(1);
                continue;
            }

            yield return (localDay, cursor, pieceEnd);
            cursor = pieceEnd;
        }
    }
}
