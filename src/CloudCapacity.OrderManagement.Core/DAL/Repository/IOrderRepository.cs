using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.DependencyInjection;

namespace CloudCapacity.OrderManagement.Core.DAL.Repository;

public interface IOrderRepository : IScopeLifetime
{
    Task<Order?> FindByKeyAsync(string customerId, string key, CancellationToken cancellationToken);
    Task<Order?> FindAsync(string customerId, Guid id, CancellationToken cancellationToken);
    Task<Order?> FindNoTrackingAsync(string customerId, Guid id, CancellationToken cancellationToken);
    Task<List<Order>> ListAsync(string customerId, int page, int pageSize, CancellationToken cancellationToken);
    Task<List<(Guid Id, string CustomerId)>> FindExpiredAsync(int limit,
        CancellationToken cancellationToken);
    void Add(Order order);
}
