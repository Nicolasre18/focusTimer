using FocusTimer.Core.Models;
using FocusTimer.Core.Options;
using FocusTimer.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace FocusTimer.Tests;

public class PersistenceTests
{
    private static readonly DateTimeOffset Base = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Database_Creates_Schema_And_Version()
    {
        using var fixture = new TempDatabase();
        using var connection = fixture.Database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
        Assert.Equal(6, Convert.ToInt32(command.ExecuteScalar()));

        command.CommandText = "PRAGMA user_version;";
        Assert.Equal(1, Convert.ToInt32(command.ExecuteScalar()));
    }

    [Fact]
    public void Session_Intervals_Idle_And_Block_Events_Roundtrip()
    {
        using var fixture = new TempDatabase();
        var sessions = new SessionStore(fixture.Database);
        var usage = new UsageStore(fixture.Database);

        var session = new Session
        {
            Kind = SessionKind.Focus,
            StartedAt = Base,
            PlannedSeconds = 1500,
            Status = SessionStatus.Running,
            LastHeartbeatAt = Base
        };
        var sessionId = sessions.Add(session);
        Assert.True(sessionId > 0);

        var intervalId = usage.AddInterval(new UsageInterval(0, sessionId, "code.exe", "Program.cs", Base, Base.AddMinutes(5), SessionKind.Focus));
        usage.UpdateIntervalEnd(intervalId, Base.AddMinutes(8));
        var idleId = usage.AddIdlePeriod(new IdlePeriod(0, sessionId, Base.AddMinutes(8), null));
        usage.UpdateIdleEnd(idleId, Base.AddMinutes(13));
        usage.AddBlockEvent(new BlockEvent(0, sessionId, "discord.exe", "Discord", Base.AddMinutes(2), BlockAction.Minimize));

        var intervals = usage.GetIntervals(Base.AddDays(-1), Base.AddDays(1));
        var @event = Assert.Single(usage.GetBlockEvents(Base.AddDays(-1), Base.AddDays(1)));
        var stored = Assert.Single(sessions.GetAll());

        Assert.Equal(TimeSpan.FromMinutes(8), intervals[0].EndedAt - intervals[0].StartedAt);
        Assert.Equal("discord.exe", @event.ProcessName);
        Assert.Equal(SessionStatus.Running, stored.Status);

        session.Status = SessionStatus.Completed;
        session.EndedAt = Base.AddMinutes(25);
        sessions.Update(session);
        Assert.Equal(SessionStatus.Completed, sessions.GetAll()[0].Status);
    }

    [Fact]
    public void Settings_And_Rules_Persist_After_New_Store_Instance()
    {
        using var fixture = new TempDatabase();
        var settings = new AppSettings
        {
            FocusMinutes = 40,
            BreakMinutes = 10,
            IdleMinutes = 7,
            SoundEnabled = false,
            AutoStartBreak = true,
            Hotkey = new Hotkey("G", true, true, true)
        };

        new SettingsStore(fixture.Database).Save(settings);
        var rules = new AppRuleStore(fixture.Database);
        rules.Add(new AppRule { ProcessName = "discord.exe", Action = BlockAction.Minimize, CreatedAt = Base });
        rules.Add(new AppRule { ProcessName = "chrome.exe", TitlePattern = "YouTube", Action = BlockAction.Close, CreatedAt = Base });

        var loadedSettings = new SettingsStore(fixture.Database).Load();
        var loadedRules = new AppRuleStore(fixture.Database).GetAll();

        Assert.Equal(40, loadedSettings.FocusMinutes);
        Assert.Equal(10, loadedSettings.BreakMinutes);
        Assert.Equal(7, loadedSettings.IdleMinutes);
        Assert.False(loadedSettings.SoundEnabled);
        Assert.True(loadedSettings.AutoStartBreak);
        Assert.Equal("G", loadedSettings.Hotkey.Key);
        Assert.True(loadedSettings.Hotkey.Shift);
        Assert.Equal(2, loadedRules.Count);
        Assert.Contains(loadedRules, rule => rule.TitlePattern == "YouTube" && rule.Action == BlockAction.Close);
    }

    [Fact]
    public void Range_Queries_Compare_Timestamps_In_Utc()
    {
        using var fixture = new TempDatabase();
        var sessions = new SessionStore(fixture.Database);
        var usage = new UsageStore(fixture.Database);
        var localTime = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.FromHours(-5));
        var utcTime = localTime.ToUniversalTime();
        var sessionId = sessions.Add(new Session
        {
            Kind = SessionKind.Focus,
            StartedAt = localTime,
            PlannedSeconds = 1500,
            Status = SessionStatus.Running,
            LastHeartbeatAt = localTime
        });

        var id = usage.AddInterval(new UsageInterval(0, sessionId, "code.exe", "Program.cs", localTime, localTime.AddMinutes(5), SessionKind.Focus));
        usage.UpdateIntervalEnd(id, localTime.AddMinutes(5));

        var found = usage.GetIntervals(utcTime.AddMinutes(-1), utcTime.AddMinutes(10));
        Assert.Single(found);
        Assert.Equal(utcTime, found[0].StartedAt);
    }

    [Fact]
    public void ClearHistory_Keeps_Rules_And_Settings()
    {
        using var fixture = new TempDatabase();
        var settingsStore = new SettingsStore(fixture.Database);
        settingsStore.Save(new AppSettings { FocusMinutes = 30 });
        var ruleStore = new AppRuleStore(fixture.Database);
        ruleStore.Add(new AppRule { ProcessName = "discord.exe", CreatedAt = Base });

        var sessionStore = new SessionStore(fixture.Database);
        var sessionId = sessionStore.Add(new Session { Kind = SessionKind.Focus, StartedAt = Base, PlannedSeconds = 1500, LastHeartbeatAt = Base });
        new UsageStore(fixture.Database).AddInterval(new UsageInterval(0, sessionId, "code.exe", "x", Base, Base.AddMinutes(1), SessionKind.Focus));

        settingsStore.ClearHistory();

        Assert.Empty(sessionStore.GetAll());
        Assert.Single(ruleStore.GetAll());
        Assert.Equal(30, settingsStore.Load().FocusMinutes);
    }

    private sealed class TempDatabase : IDisposable
    {
        public string DirectoryPath { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "focustimer-tests-" + Guid.NewGuid().ToString("N"));

        public Database Database { get; }

        public TempDatabase()
        {
            System.IO.Directory.CreateDirectory(DirectoryPath);
            Database = new Database(System.IO.Path.Combine(DirectoryPath, "focus.db"));
        }

        public void Dispose()
        {
            Database.Dispose();
            SqliteConnection.ClearAllPools();
            if (System.IO.Directory.Exists(DirectoryPath))
            {
                System.IO.Directory.Delete(DirectoryPath, recursive: true);
            }
        }
    }
}
