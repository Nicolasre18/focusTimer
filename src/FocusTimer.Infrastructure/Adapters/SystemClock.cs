using FocusTimer.Core.Ports;

namespace FocusTimer.Infrastructure.Adapters;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public long TickMs => Environment.TickCount64;
}
