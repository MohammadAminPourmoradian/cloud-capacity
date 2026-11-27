using CloudCapacity.OrderManagement.Core.Service.Model;

namespace CloudCapacity.OrderManagement.Core.DAL.Model;

public sealed class OrderItem
{
    private OrderItem() { }

    public OrderItem(Guid orderId, int position, VmRequest item)
    {
        OrderId = orderId;
        Position = position;
        Cpu = item.Cpu;
        RamMiB = item.RamMiB;
        StorageGiB = item.StorageGiB;
        PublicIpCount = item.PublicIpCount;
    }

    public Guid OrderId { get; private set; }
    public int Position { get; private set; }
    public string? LegacyRegion { get; private set; }
    public int Cpu { get; private set; }
    public int RamMiB { get; private set; }
    public int StorageGiB { get; private set; }
    public int PublicIpCount { get; private set; }
    public string[] PublicIps { get; private set; } = [];

    public void AssignPublicIps(string[] addresses)
    {
        if (addresses.Length != PublicIpCount)
            throw new InvalidOperationException("Incorrect number of IP addresses.");

        PublicIps = addresses;
    }
}
