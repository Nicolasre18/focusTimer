using FocusTimer.Core.Models;
using FocusTimer.Core.Policies;
using FocusTimer.Core.Services;
using FocusTimer.Core.State;

namespace FocusTimer.Tests;

public class ServiceTests
{
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

    [Fact]
    public void Monitoring_Accumulates_One_Interval_For_Continuous_Usage()
    {
        var fixture = CreateFixture();
        fixture.Coordinator.StartFocus();

        fixture.Monitoring.ProcessTick();
        for (var i = 0; i < 6; i++)
        {
            fixture.Clock.Advance(TimeSpan.FromSeconds(10));
            fixture.Monitoring.ProcessTick();
        }

        var interval = Assert.Single(fixture.Usage.Intervals);
        Assert.Equal("code.exe", interval.ProcessName);
        Assert.Equal(TimeSpan.FromMinutes(1), interval.EndedAt - interval.StartedAt);
    }

    [Fact]
    public void Monitoring_Splits_Interval_When_Title_Changes()
    {
        var fixture = CreateFixture();
        fixture.Coordinator.StartFocus();
        fixture.Monitoring.ProcessTick();
        fixture.Clock.Advance(TimeSpan.FromSeconds(10));
        fixture.Probe.Value = new ForegroundInfo((IntPtr)1, "code.exe", "Otro archivo");
        fixture.Monitoring.ProcessTick();

        Assert.Equal(2, fixture.Usage.Intervals.Count);
    }

    [Fact]
    public void Monitoring_Excludes_Own_Application()
    {
        var fixture = CreateFixture();
        fixture.Probe.Value = new ForegroundInfo((IntPtr)2, "focustimer.exe", "Focus Timer");
        fixture.Coordinator.StartFocus();
        fixture.Monitoring.ProcessTick();

        Assert.Empty(fixture.Usage.Intervals);
    }

    [Fact]
    public void Monitoring_Pauses_On_Idle_And_Records_Idle_Period()
    {
        var fixture = CreateFixture();
        fixture.Idle.Idle = FiveMinutes;
        fixture.Coordinator.StartFocus();
        fixture.Monitoring.ProcessTick();

        Assert.Equal(SessionState.FocusPaused, fixture.Coordinator.State);
        Assert.Empty(fixture.Usage.Intervals);
        Assert.Single(fixture.Usage.IdlePeriods);
    }

    [Fact]
    public void Blocking_Only_Runs_During_Focus_And_Cooldowns_Notifications()
    {
        var fixture = CreateFixture();
        fixture.Rules.Rules.Add(new AppRule { ProcessName = "discord.exe", Enabled = true });
        fixture.Blocking.RefreshRules();
        fixture.Probe.Value = new ForegroundInfo((IntPtr)3, "discord.exe", "Discord");
        fixture.Coordinator.StartFocus();

        fixture.Blocking.Evaluate(fixture.Probe.Value);
        fixture.Blocking.Evaluate(fixture.Probe.Value);

        Assert.Equal(2, fixture.Usage.BlockEvents.Count);
        Assert.Equal(2, fixture.Controller.Minimized.Count);
        Assert.Single(fixture.Notifications.Sounds);

        fixture.Coordinator.Stop();
        fixture.Coordinator.StartBreak();
        fixture.Blocking.Evaluate(fixture.Probe.Value);
        Assert.Equal(2, fixture.Usage.BlockEvents.Count);
    }

    [Fact]
    public void Coordinator_Marks_Orphan_Session_As_Interrupted()
    {
        var fixture = CreateFixture();
        fixture.Sessions.Items.Add(new Session
        {
            Kind = SessionKind.Focus,
            StartedAt = fixture.Clock.UtcNow.AddMinutes(-10),
            EndedAt = null,
            PlannedSeconds = 1500,
            Status = SessionStatus.Running,
            LastHeartbeatAt = fixture.Clock.UtcNow.AddMinutes(-8)
        });

        fixture.Coordinator.Recover();

        var session = Assert.Single(fixture.Sessions.Items);
        Assert.Equal(SessionStatus.Interrupted, session.Status);
        Assert.NotNull(session.EndedAt);
        Assert.Equal(SessionState.Idle, fixture.Coordinator.State);
    }

    [Fact]
    public void Sleep_Gap_Pauses_At_Last_Tick_Without_Consuming_Focus_Time()
    {
        var fixture = CreateFixture();
        fixture.Coordinator.StartFocus();
        fixture.Monitoring.ProcessTick();
        var remaining = fixture.Coordinator.Remaining;

        fixture.Clock.Advance(TimeSpan.FromMinutes(10));
        fixture.Monitoring.ProcessTick();

        Assert.Equal(SessionState.FocusPaused, fixture.Coordinator.State);
        Assert.Equal(remaining, fixture.Coordinator.Remaining);
        fixture.Coordinator.Resume();
        Assert.Equal(remaining, fixture.Coordinator.Remaining);
    }

    [Fact]
    public void Session_Lock_Pauses_Focus_Immediately()
    {
        var fixture = CreateFixture();
        fixture.Coordinator.StartFocus();
        fixture.Monitoring.ProcessTick();
        var remaining = fixture.Coordinator.Remaining;

        fixture.Idle.Lock();

        Assert.Equal(SessionState.FocusPaused, fixture.Coordinator.State);
        Assert.Equal(remaining, fixture.Coordinator.Remaining);
    }

    private static Fixture CreateFixture()
    {
        var clock = new FakeClock();
        var settings = new InMemorySettingsStore();
        var sessions = new InMemorySessionStore();
        var usage = new InMemoryUsageStore();
        var notifications = new FakeNotifications();
        var coordinator = new SessionCoordinator(settings, sessions, usage, clock, notifications);
        var idle = new FakeIdleProbe();
        var probe = new FakeForegroundProbe { Value = new ForegroundInfo((IntPtr)1, "code.exe", "Program.cs") };
        var rules = new InMemoryRuleStore();
        var controller = new FakeWindowController();
        var policy = new IdlePolicy(FiveMinutes);
        var blocking = new BlockingService(rules, controller, notifications, usage, coordinator, policy, clock);
        var monitoring = new MonitoringService(
            clock, probe, idle, usage, policy, coordinator, blocking, ["focustimer.exe"]);
        return new Fixture(clock, settings, sessions, usage, notifications, coordinator, idle, probe, rules, controller, blocking, monitoring);
    }

    private sealed record Fixture(
        FakeClock Clock,
        InMemorySettingsStore Settings,
        InMemorySessionStore Sessions,
        InMemoryUsageStore Usage,
        FakeNotifications Notifications,
        SessionCoordinator Coordinator,
        FakeIdleProbe Idle,
        FakeForegroundProbe Probe,
        InMemoryRuleStore Rules,
        FakeWindowController Controller,
        BlockingService Blocking,
        MonitoringService Monitoring);
}
