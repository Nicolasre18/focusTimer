using Microsoft.Data.Sqlite;

namespace FocusTimer.Infrastructure.Persistence;

public sealed class Database : IDisposable
{
    public string Path { get; }

    private readonly string _connectionString;

    public Database(string? path = null)
    {
        Path = path ?? System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FocusTimer",
            "focus.db");

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = Path, Mode = SqliteOpenMode.ReadWriteCreate }.ToString();
        Initialize();
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public void ClearHistory()
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM usage_interval;
            DELETE FROM idle_period;
            DELETE FROM block_event;
            DELETE FROM session;
            """;
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    private void Initialize()
    {
        using var connection = Open();
        using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA journal_mode=WAL;";
            pragma.ExecuteScalar();
        }

        using (var versionCheck = connection.CreateCommand())
        {
            versionCheck.CommandText = "PRAGMA user_version;";
            var version = Convert.ToInt32(versionCheck.ExecuteScalar());
            if (version > 1)
            {
                throw new InvalidOperationException($"Versión de base de datos no soportada: {version}");
            }
        }

        using (var schema = connection.CreateCommand())
        {
            using var transaction = connection.BeginTransaction();
            schema.Transaction = transaction;
            schema.CommandText = """
                CREATE TABLE IF NOT EXISTS setting (
                    key TEXT PRIMARY KEY,
                    value TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS session (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    kind TEXT NOT NULL,
                    started_at TEXT NOT NULL,
                    ended_at TEXT NULL,
                    planned_seconds INTEGER NOT NULL,
                    status TEXT NOT NULL,
                    auto_paused_seconds INTEGER NOT NULL DEFAULT 0,
                    last_heartbeat_at TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS usage_interval (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    session_id INTEGER NOT NULL REFERENCES session(id),
                    process_name TEXT NOT NULL,
                    window_title TEXT NOT NULL,
                    started_at TEXT NOT NULL,
                    ended_at TEXT NULL,
                    kind TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS idle_period (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    session_id INTEGER NOT NULL REFERENCES session(id),
                    started_at TEXT NOT NULL,
                    ended_at TEXT NULL
                );

                CREATE TABLE IF NOT EXISTS block_event (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    session_id INTEGER NOT NULL REFERENCES session(id),
                    process_name TEXT NOT NULL,
                    window_title TEXT NOT NULL,
                    occurred_at TEXT NOT NULL,
                    action TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS app_rule (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    process_name TEXT NOT NULL,
                    title_pattern TEXT NULL,
                    action TEXT NOT NULL,
                    enabled INTEGER NOT NULL DEFAULT 1,
                    created_at TEXT NOT NULL
                );

                PRAGMA user_version = 1;
                """;
            schema.ExecuteNonQuery();
            transaction.Commit();
        }
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
    }
}
