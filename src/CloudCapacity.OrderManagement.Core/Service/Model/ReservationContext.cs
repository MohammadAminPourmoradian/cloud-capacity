using CloudCapacity.OrderManagement.Core.Enum;

namespace CloudCapacity.OrderManagement.Core.Service.Model;

public sealed record ReservationContext(
    List<ReservationDemand> Demand,
    Dictionary<(string Region, ResourceType Resource), long> Available,
    Dictionary<ResourceType, long> Used,
    CustomerLimits Limits);
