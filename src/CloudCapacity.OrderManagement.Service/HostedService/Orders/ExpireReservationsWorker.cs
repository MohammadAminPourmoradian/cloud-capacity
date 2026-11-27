using CloudCapacity.OrderManagement.Core.Config;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CloudCapacity.OrderManagement.Service.HostedService.Orders;

public sealed class ExpireReservationsWorker(IServiceScopeFactory scopes, IOptions<ReservationOptions> options,
    ILogger<ExpireReservationsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.SweepInterval);
        do
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Reservation sweep failed. The worker will retry.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        List<(Guid Id, string CustomerId)> expired;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            expired = await mediator.Send(new FindExpiredOrdersQuery(10), cancellationToken);
        }

        foreach (var (id, customerId) in expired)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                var result = await mediator.Send(new CompleteOrderCommand(customerId, id, OrderStatus.Expired),
                    cancellationToken);
                if (!result.HasError)
                    logger.LogInformation("Reservation {OrderId} expired.", id);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Failed to expire reservation {OrderId}.", id);
            }
        }
    }
}
