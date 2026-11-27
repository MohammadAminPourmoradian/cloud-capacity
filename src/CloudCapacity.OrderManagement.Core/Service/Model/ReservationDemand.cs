using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.Enum;

namespace CloudCapacity.OrderManagement.Core.Service.Model;

public sealed record ReservationDemand(string Region, ResourceType Resource, long Amount)
{
    public static List<ReservationDemand> FromOrder(Order order)
    {
        var demand = new List<ReservationDemand>();
        foreach (var region in order.Items.GroupBy(item => order.Region ?? item.LegacyRegion ??
                     throw new InvalidOperationException("The order item has no region.")))
        {
            demand.Add(new ReservationDemand(region.Key, ResourceType.Cpu, region.Sum(item => (long)item.Cpu)));
            demand.Add(new ReservationDemand(region.Key, ResourceType.RamMiB, region.Sum(item => (long)item.RamMiB)));
            demand.Add(new ReservationDemand(region.Key, ResourceType.StorageGiB,
                region.Sum(item => (long)item.StorageGiB)));

            var ipCount = region.Sum(item => (long)item.PublicIpCount);
            if (ipCount > 0)
                demand.Add(new ReservationDemand(region.Key, ResourceType.PublicIp, ipCount));
        }

        return demand;
    }
}
