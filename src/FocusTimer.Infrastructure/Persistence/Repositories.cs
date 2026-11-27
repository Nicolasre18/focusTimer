using System.Globalization;
using FocusTimer.Core.Models;
using FocusTimer.Core.Ports;
using Microsoft.Data.Sqlite;

namespace FocusTimer.Infrastructure.Persistence;

internal static class Db
{
    // SQLite stores timestamps as text and compares them lexicographically, so every
    // value must use the same offset. Persisting UTC keeps range queries correct
    // regardless of the machine's time zone.
    public static string Format(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    public static DateTimeOffset Parse(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    public static DateTimeOffset? ParseNullable(object? value) =>
        value is null or DBNull ? null : Parse((string)value);
}

public sealed class SessionStore : ISessionStore
{
    private readonly Database _database;

    public SessionStore(Database database) => _database = database;

    public long Add(Session session)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO session (kind, started_at, ended_at, planned_seconds, status, auto_paused_seconds, last_heartbeat_at)
            VALUES ($kind, $started, $ended, $planned, $status, $paused, $heartbeat);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$kind", session.Kind.ToString());
        command.Parameters.AddWithValue("$started", Db.Format(session.StartedAt));
        command.Parameters.AddWithValue("$ended", session.EndedAt is null ? DBNull.Value : Db.Format(session.EndedAt.Value));
        command.Parameters.AddWithValue("$planned", session.PlannedSeconds);
        command.Parameters.AddWithValue("$status", session.Status.ToString());
        command.Parameters.AddWithValue("$paused", session.PausedSeconds);
        command.Parameters.AddWithValue("$heartbeat", Db.Format(session.LastHeartbeatAt));
        session.Id = (long)command.ExecuteScalar()!;
        return session.Id;
    }

    public void Update(Session session)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE session SET
                ended_at = $ended,
                status = $status,
                auto_paused_seconds = $paused,
                last_heartbeat_at = $heartbeat
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", session.Id);
        command.Parameters.AddWithValue("$ended", session.EndedAt is null ? DBNull.Value : Db.Format(session.EndedAt.Value));
        command.Parameters.AddWithValue("$status", session.Status.ToString());
        command.Parameters.AddWithValue("$paused", session.PausedSeconds);
        command.Parameters.AddWithValue("$heartbeat", Db.Format(session.LastHeartbeatAt));
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<Session> GetAll() => Read(null, null);

    public IReadOnlyList<Session> GetByRange(DateTimeOffset fromUtc, DateTimeOffset toUtc) =>
        Read(Db.Format(fromUtc), Db.Format(toUtc));

    private IReadOnlyList<Session> Read(string? from, string? to)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, kind, started_at, ended_at, planned_seconds, status, auto_paused_seconds, last_heartbeat_at
            FROM session
            WHERE ($from IS NULL OR started_at >= $from)
              AND ($to IS NULL OR started_at <= $to)
            ORDER BY started_at;
            """;
        command.Parameters.AddWithValue("$from", (object?)from ?? DBNull.Value);
        command.Parameters.AddWithValue("$to", (object?)to ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        var result = new List<Session>();
        while (reader.Read())
        {
            result.Add(new Session
            {
                Id = reader.GetInt64(0),
                Kind = Enum.Parse<SessionKind>(reader.GetString(1)),
                StartedAt = Db.Parse(reader.GetString(2)),
                EndedAt = Db.ParseNullable(reader.GetValue(3)),
                PlannedSeconds = reader.GetInt32(4),
                Status = Enum.Parse<SessionStatus>(reader.GetString(5)),
                PausedSeconds = reader.GetInt32(6),
                LastHeartbeatAt = Db.Parse(reader.GetString(7))
            });
        }
        return result;
    }
}

public sealed class UsageStore : IUsageStore
{
    private readonly Database _database;

    public UsageStore(Database database) => _database = database;

    public long AddInterval(UsageInterval interval)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO usage_interval (session_id, process_name, window_title, started_at, ended_at, kind)
            VALUES ($session, $process, $title, $start, $end, $kind);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$session", interval.SessionId);
        command.Parameters.AddWithValue("$process", interval.ProcessName);
        command.Parameters.AddWithValue("$title", interval.WindowTitle);
        command.Parameters.AddWithValue("$start", Db.Format(interval.StartedAt));
        command.Parameters.AddWithValue("$end", interval.EndedAt is null ? DBNull.Value : Db.Format(interval.EndedAt.Value));
        command.Parameters.AddWithValue("$kind", interval.Kind.ToString());
        return (long)command.ExecuteScalar()!;
    }

    public void UpdateIntervalEnd(long id, DateTimeOffset endedAt) =>
        UpdateEnd("usage_interval", id, endedAt);

    public long AddIdlePeriod(IdlePeriod period)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO idle_period (session_id, started_at, ended_at)
            VALUES ($session, $start, $end);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$session", period.SessionId);
        command.Parameters.AddWithValue("$start", Db.Format(period.StartedAt));
        command.Parameters.AddWithValue("$end", period.EndedAt is null ? DBNull.Value : Db.Format(period.EndedAt.Value));
        return (long)command.ExecuteScalar()!;
    }

    public void UpdateIdleEnd(long id, DateTimeOffset endedAt) =>
        UpdateEnd("idle_period", id, endedAt);

    public void AddBlockEvent(BlockEvent blockEvent)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO block_event (session_id, process_name, window_title, occurred_at, action)
            VALUES ($session, $process, $title, $at, $action);
            """;
        command.Parameters.AddWithValue("$session", blockEvent.SessionId);
        command.Parameters.AddWithValue("$process", blockEvent.ProcessName);
        command.Parameters.AddWithValue("$title", blockEvent.WindowTitle);
        command.Parameters.AddWithValue("$at", Db.Format(blockEvent.OccurredAt));
        command.Parameters.AddWithValue("$action", blockEvent.Action.ToString());
        command.ExecuteNonQuery();
    }

    public void CloseOpenRecords(DateTimeOffset end)
    {
        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE usage_interval SET ended_at = $end WHERE ended_at IS NULL;
            UPDATE idle_period SET ended_at = $end WHERE ended_at IS NULL;
            """;
        command.Parameters.AddWithValue("$end", Db.Format(end));
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    public IReadOnlyList<UsageInterval> GetIntervals(DateTimeOffset fromUtc, DateTimeOffset toUtc)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, session_id, process_name, window_title, started_at, ended_at, kind
            FROM usage_interval
            WHERE started_at >= $from AND started_at <= $to
            ORDER BY started_at;
            """;
        command.Parameters.AddWithValue("$from", Db.Format(fromUtc));
        command.Parameters.AddWithValue("$to", Db.Format(toUtc));
        using var reader = command.ExecuteReader();
        var result = new List<UsageInterval>();
        while (reader.Read())
        {
            result.Add(new UsageInterval(
                reader.GetInt64(0),
                reader.GetInt64(1),
                reader.GetString(2),
                reader.GetString(3),
                Db.Parse(reader.GetString(4)),
                Db.ParseNullable(reader.GetValue(5)),
                Enum.Parse<SessionKind>(reader.GetString(6))));
        }
        return result;
    }

    public IReadOnlyList<BlockEvent> GetBlockEvents(DateTimeOffset fromUtc, DateTimeOffset toUtc)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, session_id, process_name, window_title, occurred_at, action
            FROM block_event
            WHERE occurred_at >= $from AND occurred_at <= $to
            ORDER BY occurred_at;
            """;
        command.Parameters.AddWithValue("$from", Db.Format(fromUtc));
        command.Parameters.AddWithValue("$to", Db.Format(toUtc));
        using var reader = command.ExecuteReader();
        var result = new List<BlockEvent>();
        while (reader.Read())
        {
            result.Add(new BlockEvent(
                reader.GetInt64(0),
                reader.GetInt64(1),
                reader.GetString(2),
                reader.GetString(3),
                Db.Parse(reader.GetString(4)),
                Enum.Parse<BlockAction>(reader.GetString(5))));
        }
        return result;
    }

    private void UpdateEnd(string table, long id, DateTimeOffset endedAt)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"UPDATE {table} SET ended_at = $end WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$end", Db.Format(endedAt));
        command.ExecuteNonQuery();
    }
}
