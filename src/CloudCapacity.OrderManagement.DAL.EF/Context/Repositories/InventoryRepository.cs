using CloudCapacity.OrderManagement.Core.DAL.Repository;
using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.DAL.EF.Context;
using Microsoft.EntityFrameworkCore;

namespace CloudCapacity.OrderManagement.DAL.EF.Context.Repositories;

public sealed class InventoryRepository(ApplicationDbContext context) : IInventoryRepository
{
    public Task<bool> RegionExistsAsync(string region, CancellationToken cancellationToken) =>
        context.Regions.AnyAsync(item => item.Code == region, cancellationToken);

    public async Task<List<IpAddress>> GetAvailableIpsAsync(string region, int count,
        CancellationToken cancellationToken) =>
        await context.IpAddresses.Where(ip => ip.OrderId == null && ip.Region == region)
            .OrderBy(ip => ip.Address).Take(count).ToListAsync(cancellationToken);

    public async Task<List<IpAddress>> GetOrderIpsAsync(Guid id, CancellationToken cancellationToken) =>
        await context.IpAddresses.Where(ip => ip.OrderId == id).ToListAsync(cancellationToken);
}
