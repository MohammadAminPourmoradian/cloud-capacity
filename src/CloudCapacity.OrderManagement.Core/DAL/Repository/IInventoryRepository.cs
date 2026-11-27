using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.DependencyInjection;

namespace CloudCapacity.OrderManagement.Core.DAL.Repository;

public interface IInventoryRepository : IScopeLifetime
{
    Task<bool> RegionExistsAsync(string region, CancellationToken cancellationToken);
    Task<List<IpAddress>> GetAvailableIpsAsync(string region, int count, CancellationToken cancellationToken);
    Task<List<IpAddress>> GetOrderIpsAsync(Guid id, CancellationToken cancellationToken);
}
