using MediatR;
using CloudCapacity.OrderManagement.Core.Config;
using CloudCapacity.OrderManagement.Service.Behaviors;
using CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;
using CloudCapacity.OrderManagement.Service.HostedService.Orders;
using CloudCapacity.OrderManagement.Service.Services.Orders;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CloudCapacity.OrderManagement.Service.DependencyInjection;

public static class ServiceConfiguration
{
    public static IServiceCollection AddOrderApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssemblyContaining<RegisterOrderCommandHandler>();
            options.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddTransient<IPipelineBehavior<RegisterOrderCommand, OrderCommandRes>,
            CustomerOrderLockBehavior<RegisterOrderCommand>>();
        services.AddTransient<IPipelineBehavior<CompleteOrderCommand, OrderCommandRes>,
            CustomerOrderLockBehavior<CompleteOrderCommand>>();
        services.AddSingleton<ReservationRuleEngine>();

        var holdSeconds = Math.Clamp(configuration.GetValue("Reservation:HoldSeconds", 600), 1, 86_400);
        var sweepSeconds = Math.Clamp(configuration.GetValue("Reservation:SweepSeconds", 5), 1, 300);
        services.Configure<ReservationOptions>(options =>
        {
            options.HoldDuration = TimeSpan.FromSeconds(holdSeconds);
            options.SweepInterval = TimeSpan.FromSeconds(sweepSeconds);
        });
        if (configuration.GetValue("Reservation:WorkerEnabled", true))
            services.AddHostedService<ExpireReservationsWorker>();

        services.AddCustomerLimitsClient(configuration);

        return services;
    }
}
