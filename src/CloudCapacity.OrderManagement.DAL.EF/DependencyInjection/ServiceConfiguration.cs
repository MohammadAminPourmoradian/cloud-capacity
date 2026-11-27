using CloudCapacity.OrderManagement.Core.DAL;
using CloudCapacity.OrderManagement.DAL.EF.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CloudCapacity.OrderManagement.DAL.EF.DependencyInjection;

public static class ServiceConfiguration
{
    public static IServiceCollection AddOrderPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, provider => provider.CommandTimeout(5)));
        services.AddScoped<IOrderUnitOfWork>(provider => provider.GetRequiredService<ApplicationDbContext>());
        return services;
    }
}
