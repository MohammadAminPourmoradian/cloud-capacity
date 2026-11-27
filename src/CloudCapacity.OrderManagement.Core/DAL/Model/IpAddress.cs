namespace CloudCapacity.OrderManagement.Core.DAL.Model;

public sealed class IpAddress
{
    private IpAddress() { }

    public IpAddress(string address, string region)
    {
        Address = address;
        Region = region;
    }

    public string Address { get; private set; } = null!;
    public string Region { get; private set; } = null!;
    public Guid? OrderId { get; private set; }

    public void Reserve(Guid orderId)
    {
        if (OrderId.HasValue)
            throw new InvalidOperationException("IP address is already assigned.");

        OrderId = orderId;
    }

    public void Release(Guid orderId)
    {
        if (OrderId != orderId)
            throw new InvalidOperationException("IP address belongs to another order.");

        OrderId = null;
    }
}
