using FocusTimer.Core.Models;
using FocusTimer.Core.State;

namespace FocusTimer.Tests;

public class SessionStateMachineTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Start_Pauses_And_Resumes_Without_Consuming_Paused_Time()
    {
        var machine = new SessionStateMachine();
        Assert.True(machine.Start(SessionKind.Focus, Start, TimeSpan.FromMinutes(25), out var session));
        Assert.Equal(SessionState.FocusRunning, machine.State);

        Assert.True(machine.Pause(Start.AddMinutes(5)));
        Assert.Equal(SessionState.FocusPaused, machine.State);
        Assert.Equal(TimeSpan.FromMinutes(20), machine.Remaining(Start.AddMinutes(10)));

        Assert.True(machine.Resume(Start.AddMinutes(15)));
        Assert.Equal(TimeSpan.FromMinutes(15), machine.Remaining(Start.AddMinutes(20)));
        Assert.Equal(600, session.PausedSeconds);
    }

    [Fact]
    public void Only_One_Active_Session_Is_Allowed()
    {
        var machine = new SessionStateMachine();
        machine.Start(SessionKind.Focus, Start, TimeSpan.FromMinutes(25), out _);
        Assert.False(machine.Start(SessionKind.Break, Start, TimeSpan.FromMinutes(5), out _));
        Assert.Equal(SessionState.FocusRunning, machine.State);
    }

    [Fact]
    public void Complete_Marks_Session_And_Returns_To_Idle()
    {
        var machine = new SessionStateMachine();
        machine.Start(SessionKind.Focus, Start, TimeSpan.FromMinutes(25), out var session);
        Assert.Null(machine.Complete(Start.AddMinutes(24)));
        Assert.NotNull(machine.Complete(Start.AddMinutes(26)));
        Assert.Equal(SessionStatus.Completed, session.Status);
        Assert.Equal(SessionState.Idle, machine.State);
    }

    [Fact]
    public void Stop_Ends_An_Active_Session()
    {
        var machine = new SessionStateMachine();
        machine.Start(SessionKind.Break, Start, TimeSpan.FromMinutes(5), out var session);
        Assert.NotNull(machine.Stop(Start.AddMinutes(2)));
        Assert.Equal(SessionStatus.Stopped, session.Status);
        Assert.Equal(SessionState.Idle, machine.State);
    }

    [Fact]
    public void Paused_Session_Does_Not_Complete()
    {
        var machine = new SessionStateMachine();
        machine.Start(SessionKind.Focus, Start, TimeSpan.FromMinutes(25), out _);
        machine.Pause(Start.AddMinutes(1));
        Assert.Null(machine.Complete(Start.AddHours(2)));
    }
}
