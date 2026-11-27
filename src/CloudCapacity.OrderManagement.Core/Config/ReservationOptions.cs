namespace CloudCapacity.OrderManagement.Core.Config;

public sealed class ReservationOptions
{
    public TimeSpan HoldDuration { get; set; }
    public TimeSpan SweepInterval { get; set; }
}
