using BasicCrm.Service.Abstractions;

namespace BasicCrm.Service.Tests.Support;

public class FixedClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 13, 15, 0, 0, DateTimeKind.Utc);
    public DateTime LocalNow { get; set; } = new(2026, 12, 13, 12, 0, 0, DateTimeKind.Local);
}
