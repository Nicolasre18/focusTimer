using FocusTimer.Core.Models;

namespace FocusTimer.Core.Policies;

public sealed class IdlePolicy
{
    public TimeSpan Threshold { get; set; }

    public IdlePolicy(TimeSpan threshold)
    {
        Threshold = threshold > TimeSpan.Zero ? threshold : TimeSpan.FromMinutes(5);
    }

    public bool IsIdle(TimeSpan idleTime) => idleTime >= Threshold;

    public bool ShouldBlock(SessionState state) => state == SessionState.FocusRunning;

    public bool ShouldTrack(SessionState state) => state is SessionState.FocusRunning or SessionState.BreakRunning;
}
