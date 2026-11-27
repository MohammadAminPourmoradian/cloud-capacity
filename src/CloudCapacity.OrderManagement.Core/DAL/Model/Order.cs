using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.Service.Model;

namespace CloudCapacity.OrderManagement.Core.DAL.Model;

public sealed class Order
{
    private Order() { }

    public Order(string customerId, string idempotencyKey, string region, DateTimeOffset now,
        VmRequest item)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        IdempotencyKey = idempotencyKey;
        Region = region;
        CreatedAt = UpdatedAt = now;
        Items = [new OrderItem(Id, 0, item)];
    }

    public Guid Id { get; private set; }
    public string CustomerId { get; private set; } = null!;
    public string IdempotencyKey { get; private set; } = null!;
    public string? Region { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public string? RejectionCode { get; private set; }
    public List<OrderItem> Items { get; private set; } = [];

    public void Reserve(DateTimeOffset now, TimeSpan duration)
    {
        Status = OrderStatus.Reserved;
        ExpiresAt = now.Add(duration);
        UpdatedAt = now;
    }

    public void Reject(string reason)
    {
        Status = OrderStatus.Rejected;
        RejectionCode = reason;
    }

    public void Complete(OrderStatus status, DateTimeOffset now)
    {
        if (Status != OrderStatus.Reserved ||
            status is not (OrderStatus.Finalized or OrderStatus.Cancelled or OrderStatus.Expired))
            throw new InvalidOperationException("Invalid reservation transition.");

        Status = status;
        UpdatedAt = now;
    }
}
