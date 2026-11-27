using CloudCapacity.OrderManagement.Core.DependencyInjection;
using CloudCapacity.OrderManagement.DAL.EF.Context;
using CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;

namespace CloudCapacity.OrderManagement.Api.DependencyInjection;

public static class ServiceRegistration
{
    public static IServiceCollection RegisterServices(this IServiceCollection services)
    {
        services.Scan(scan => scan.FromAssembliesOf(typeof(RegisterOrderCommandHandler), typeof(ApplicationDbContext))
            .AddClasses(classes => classes.AssignableTo<IScopeLifetime>())
            .AsImplementedInterfaces(IsContract)
            .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo<ISingletonLifetime>())
            .AsImplementedInterfaces(IsContract)
            .WithSingletonLifetime()
            .AddClasses(classes => classes.AssignableTo<ITransientLifetime>())
            .AsImplementedInterfaces(IsContract)
            .WithTransientLifetime());
        return services;
    }

    private static bool IsContract(Type type) =>
        type != typeof(IScopeLifetime) && type != typeof(ISingletonLifetime) && type != typeof(ITransientLifetime);
}
