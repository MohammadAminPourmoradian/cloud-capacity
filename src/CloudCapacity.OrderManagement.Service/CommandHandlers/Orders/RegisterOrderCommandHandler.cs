using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.Core.Config;
using CloudCapacity.OrderManagement.Core.DAL;
using CloudCapacity.OrderManagement.Core.DAL.Repository;
using CloudCapacity.OrderManagement.Core.DAL.Repository.Ledger;
using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.Service.Model;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;
using CloudCapacity.OrderManagement.Core.Service.Interface;
using CloudCapacity.OrderManagement.Service.Services.Orders;
using MediatR;
using Microsoft.Extensions.Options;
using CloudCapacity.OrderManagement.Service.CommandHandlers.Ledger;

namespace CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;

public sealed record RegisterOrderCommand(string CustomerId, string Key, string Region, VmRequest Item)
    : IRequest<OrderCommandRes>, ICustomerOrderRequest;

public sealed class RegisterOrderCommandHandler(
    IOrderRepository repository,
    ILedgerAccountRepository accounts,
    IMediator mediator,
    IInventoryRepository inventory,
    IOrderUnitOfWork unitOfWork,
    ICustomerLimitsClient customerLimits,
    ReservationRuleEngine ruleEngine,
    IOptions<ReservationOptions> options)
    : IRequestHandler<RegisterOrderCommand, OrderCommandRes>
{
    public async Task<OrderCommandRes> Handle(RegisterOrderCommand command,
        CancellationToken cancellationToken)
    {
        var existing = await repository.FindByKeyAsync(command.CustomerId, command.Key, cancellationToken);
        if (existing is not null)
            return OrderCommandRes.Success(existing);

        var limits = await customerLimits.GetAsync(command.CustomerId, cancellationToken);
        if (limits is null)
            return OrderCommandRes.Failure("CUSTOMER_NOT_FOUND", "Customer was not found.");

        var region = command.Region.Trim().ToLowerInvariant();
        var unknownRegion = !await inventory.RegionExistsAsync(region, cancellationToken);
        if (unknownRegion)
            return OrderCommandRes.Failure("unknownRegion", "Region was not found.");

        return await unitOfWork.ExecuteTransactionalAsync(async () =>
        {
            var now = DateTimeOffset.UtcNow;
            var order = new Order(command.CustomerId, command.Key, region, now, command.Item);

            var demand = ReservationDemand.FromOrder(order);
            var stock = await accounts.LockAccountsAsync(LedgerAccount.SystemOwner, demand,
                [LedgerPurpose.Available], cancellationToken);
            var balances = await accounts.LockAccountsAsync(command.CustomerId, demand,
                [LedgerPurpose.Reserved], cancellationToken);
            var allocated = await accounts.GetAccountsAsync(command.CustomerId, LedgerPurpose.Allocated, cancellationToken);
            var context = new ReservationContext(demand,
                stock.ToDictionary(account => (account.Region, account.Resource), account => account.Balance),
                balances.Concat(allocated).GroupBy(account => account.Resource)
                    .ToDictionary(group => group.Key, group => group.Sum(account => account.Balance)), limits);
            var failure = ruleEngine.Check(context);
            if (failure is not null)
                return OrderCommandRes.Failure(failure, failure == "CAPACITY_UNAVAILABLE"
                    ? "The requested capacity is unavailable in this region."
                    : "The request exceeds the customer's remaining quota.");

            repository.Add(order);
            await AssignIpsAsync(order, region, cancellationToken);
            order.Reserve(DateTimeOffset.UtcNow, options.Value.HoldDuration);
            await mediator.Send(new PostReservationLedgerCommand(order, LedgerOperation.Reserve, demand,
                order.UpdatedAt, stock, balances), cancellationToken);
            return OrderCommandRes.Success(order);
        }, cancellationToken);
    }

    private async Task AssignIpsAsync(Order order, string region, CancellationToken cancellationToken)
    {
        var item = order.Items[0];
        if (item.PublicIpCount == 0)
            return;

        var available = await inventory.GetAvailableIpsAsync(region, item.PublicIpCount, cancellationToken);
        if (available.Count < item.PublicIpCount)
            throw new Exception("Not enough free public IP addresses for the reservation.");

        var addresses = new List<string>();
        foreach (var ip in available)
        {
            ip.Reserve(order.Id);
            addresses.Add(ip.Address);
        }

        item.AssignPublicIps(addresses.ToArray());
    }

}
