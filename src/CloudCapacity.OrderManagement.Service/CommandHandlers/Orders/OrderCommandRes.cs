using System.Text.Json.Serialization;
using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.Service.Model;

namespace CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;

public sealed class OrderCommandRes : ServiceResponse
{
    public Guid Id { get; private init; }
    public string CustomerId { get; private init; } = string.Empty;
    public string? Region { get; private init; }
    public OrderStatus Status { get; private init; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset UpdatedAt { get; private init; }
    public DateTimeOffset? ExpiresAt { get; private init; }
    public string? RejectionCode { get; private init; }
    public List<OrderItemRes> Items { get; private init; } = [];

    public static OrderCommandRes Success(Order order) => new()
    {
        Id = order.Id,
        CustomerId = order.CustomerId,
        Region = order.Region,
        Status = order.Status,
        CreatedAt = order.CreatedAt,
        UpdatedAt = order.UpdatedAt,
        ExpiresAt = order.ExpiresAt,
        RejectionCode = order.RejectionCode,
        Items = order.Items.OrderBy(item => item.Position)
            .Select(item => new OrderItemRes(item.LegacyRegion, item.Cpu, item.RamMiB, item.StorageGiB,
                item.PublicIpCount, item.PublicIps.ToList())).ToList()
    };

    public static OrderCommandRes Failure(string code, string message, Order? order = null) => new()
    {
        Error = new ServiceError(code, message, order is null ? null : Success(order))
    };
}

public sealed record OrderItemRes(
     string? Region, int Cpu, int RamMiB, int StorageGiB, int PublicIpCount, List<string> PublicIps);
