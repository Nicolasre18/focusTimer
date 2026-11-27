using System.Globalization;
using System.Text.Json;
using FocusTimer.Core.Models;
using FocusTimer.Core.Options;
using FocusTimer.Core.Ports;
using Microsoft.Data.Sqlite;

namespace FocusTimer.Infrastructure.Persistence;

public sealed class SettingsStore : ISettingsStore
{
    private readonly Database _database;

    public SettingsStore(Database database) => _database = database;

    public string DatabasePath => _database.Path;

    public AppSettings Load()
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using (var connection = _database.Open())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT key, value FROM setting;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                values[reader.GetString(0)] = reader.GetString(1);
            }
        }

        var settings = new AppSettings();
        if (values.Count == 0)
        {
            return settings;
        }

        if (TryInt(values, "focusMinutes", out var focus)) settings.FocusMinutes = focus;
        if (TryInt(values, "breakMinutes", out var breakMinutes)) settings.BreakMinutes = breakMinutes;
        if (TryInt(values, "idleMinutes", out var idle)) settings.IdleMinutes = idle;
        if (TryBool(values, "soundEnabled", out var sound)) settings.SoundEnabled = sound;
        if (TryBool(values, "autoStartBreak", out var autoBreak)) settings.AutoStartBreak = autoBreak;
        if (TryBool(values, "startWithWindows", out var autostart)) settings.StartWithWindows = autostart;
        if (values.TryGetValue("hotkey", out var hotkeyText))
        {
            try
            {
                var hotkey = JsonSerializer.Deserialize<Hotkey>(hotkeyText);
                if (hotkey is not null && !string.IsNullOrWhiteSpace(hotkey.Key))
                {
                    settings.Hotkey = hotkey;
                }
            }
            catch (JsonException)
            {
                // Conservar el atajo por defecto si el valor guardado es inválido.
            }
        }
        return settings;
    }

    public void Save(AppSettings settings)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["focusMinutes"] = settings.FocusMinutes.ToString(CultureInfo.InvariantCulture),
            ["breakMinutes"] = settings.BreakMinutes.ToString(CultureInfo.InvariantCulture),
            ["idleMinutes"] = settings.IdleMinutes.ToString(CultureInfo.InvariantCulture),
            ["soundEnabled"] = settings.SoundEnabled.ToString(),
            ["autoStartBreak"] = settings.AutoStartBreak.ToString(),
            ["startWithWindows"] = settings.StartWithWindows.ToString(),
            ["hotkey"] = JsonSerializer.Serialize(settings.Hotkey)
        };

        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO setting (key, value) VALUES ($key, $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        var key = command.Parameters.Add("$key", SqliteType.Text);
        var value = command.Parameters.Add("$value", SqliteType.Text);
        foreach (var pair in values)
        {
            key.Value = pair.Key;
            value.Value = pair.Value;
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public void ClearHistory() => _database.ClearHistory();

    private static bool TryInt(IReadOnlyDictionary<string, string> values, string key, out int result) =>
        int.TryParse(values.GetValueOrDefault(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);

    private static bool TryBool(IReadOnlyDictionary<string, string> values, string key, out bool result) =>
        bool.TryParse(values.GetValueOrDefault(key), out result);
}

public sealed class AppRuleStore : IAppRuleStore
{
    private readonly Database _database;

    public AppRuleStore(Database database) => _database = database;

    public IReadOnlyList<AppRule> GetAll()
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, process_name, title_pattern, action, enabled, created_at
            FROM app_rule ORDER BY process_name, id;
            """;
        using var reader = command.ExecuteReader();
        var rules = new List<AppRule>();
        while (reader.Read())
        {
            rules.Add(new AppRule
            {
                Id = reader.GetInt64(0),
                ProcessName = reader.GetString(1),
                TitlePattern = reader.IsDBNull(2) ? null : reader.GetString(2),
                Action = Enum.Parse<BlockAction>(reader.GetString(3)),
                Enabled = reader.GetInt32(4) == 1,
                CreatedAt = Db.Parse(reader.GetString(5))
            });
        }
        return rules;
    }

    public long Add(AppRule rule)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO app_rule (process_name, title_pattern, action, enabled, created_at)
            VALUES ($process, $title, $action, $enabled, $created);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$process", rule.ProcessName);
        command.Parameters.AddWithValue("$title", (object?)rule.TitlePattern ?? DBNull.Value);
        command.Parameters.AddWithValue("$action", rule.Action.ToString());
        command.Parameters.AddWithValue("$enabled", rule.Enabled ? 1 : 0);
        command.Parameters.AddWithValue("$created", Db.Format(rule.CreatedAt));
        rule.Id = (long)command.ExecuteScalar()!;
        return rule.Id;
    }

    public void Update(AppRule rule)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE app_rule SET process_name = $process, title_pattern = $title,
                action = $action, enabled = $enabled WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", rule.Id);
        command.Parameters.AddWithValue("$process", rule.ProcessName);
        command.Parameters.AddWithValue("$title", (object?)rule.TitlePattern ?? DBNull.Value);
        command.Parameters.AddWithValue("$action", rule.Action.ToString());
        command.Parameters.AddWithValue("$enabled", rule.Enabled ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void Delete(long id)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM app_rule WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }
}
