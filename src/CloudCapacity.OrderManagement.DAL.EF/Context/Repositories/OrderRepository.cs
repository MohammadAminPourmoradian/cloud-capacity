using CloudCapacity.OrderManagement.Core.DAL.Repository;
using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.DAL.EF.Context;
using Microsoft.EntityFrameworkCore;

namespace CloudCapacity.OrderManagement.DAL.EF.Context.Repositories;

public sealed class OrderRepository(ApplicationDbContext context) : IOrderRepository
{
    public Task<Order?> FindByKeyAsync(string customerId, string key, CancellationToken cancellationToken) =>
        context.Orders.AsNoTracking().Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.CustomerId == customerId && order.IdempotencyKey == key,
                cancellationToken);

    public Task<Order?> FindAsync(string customerId, Guid id, CancellationToken cancellationToken) =>
        context.Orders.Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.Id == id && order.CustomerId == customerId, cancellationToken);

    public Task<Order?> FindNoTrackingAsync(string customerId, Guid id, CancellationToken cancellationToken) =>
        context.Orders.AsNoTracking().Include(order => order.Items)
            .FirstOrDefaultAsync(order => order.Id == id && order.CustomerId == customerId, cancellationToken);

    public async Task<List<Order>> ListAsync(string customerId, int page, int pageSize,
        CancellationToken cancellationToken) =>
        await context.Orders.AsNoTracking().Where(order => order.CustomerId == customerId)
            .OrderByDescending(order => order.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).Include(order => order.Items)
            .ToListAsync(cancellationToken);

    public async Task<List<(Guid Id, string CustomerId)>> FindExpiredAsync(int limit,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var orders = await context.Orders.AsNoTracking()
            .Where(order => order.Status == OrderStatus.Reserved && order.ExpiresAt <= now)
            .OrderBy(order => order.ExpiresAt).ThenBy(order => order.Id)
            .Take(limit).Select(order => new { order.Id, order.CustomerId }).ToListAsync(cancellationToken);

        return orders.Select(order => (order.Id, order.CustomerId)).ToList();
    }

    public void Add(Order order) => context.Orders.Add(order);
}
