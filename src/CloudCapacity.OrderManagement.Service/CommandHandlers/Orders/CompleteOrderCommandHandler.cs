using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.Core.DAL;
using CloudCapacity.OrderManagement.Core.DAL.Repository;
using CloudCapacity.OrderManagement.Core.DAL.Repository.Ledger;
using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.Service.Interface;
using CloudCapacity.OrderManagement.Core.Service.Model;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;
using MediatR;
using CloudCapacity.OrderManagement.Service.CommandHandlers.Ledger;

namespace CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;

public sealed record CompleteOrderCommand(string CustomerId, Guid Id, OrderStatus TargetStatus)
    : IRequest<OrderCommandRes>, ICustomerOrderRequest;

public sealed class CompleteOrderCommandHandler(
    IOrderRepository repository,
    ILedgerAccountRepository accounts,
    IMediator mediator,
    IInventoryRepository inventory,
    IOrderUnitOfWork unitOfWork)
    : IRequestHandler<CompleteOrderCommand, OrderCommandRes>
{
    public async Task<OrderCommandRes> Handle(CompleteOrderCommand command,
        CancellationToken cancellationToken)
    {
        var (customerId, id, targetStatus) = command;
        var order = await repository.FindAsync(customerId, id, cancellationToken);
        if (order is null)
            return OrderCommandRes.Failure("ORDER_NOT_FOUND", "Order was not found.");

        if (targetStatus is not (OrderStatus.Finalized or OrderStatus.Cancelled or OrderStatus.Expired))
            throw new ArgumentOutOfRangeException(nameof(command), targetStatus,
                "The target status must complete a reservation.");

        if (order.Status != OrderStatus.Reserved)
            return TransitionResult(order, targetStatus);


        return await unitOfWork.ExecuteTransactionalAsync(async () =>
        {
            var now = DateTimeOffset.UtcNow;
            if (now >= order.ExpiresAt)
                order.Complete(OrderStatus.Expired, now);
            else if (targetStatus == OrderStatus.Expired)
                return TransitionResult(order, targetStatus);
            else
                order.Complete(targetStatus, now);

            var operation = order.Status == OrderStatus.Finalized ? LedgerOperation.Finalize : LedgerOperation.Release;
            var demand = ReservationDemand.FromOrder(order);
            var stock = operation == LedgerOperation.Release
                ? await accounts.LockAccountsAsync(LedgerAccount.SystemOwner, demand,
                    [LedgerPurpose.Available], cancellationToken)
                : [];
            var balances = await accounts.LockAccountsAsync(customerId, demand,
                operation == LedgerOperation.Finalize ? [LedgerPurpose.Reserved, LedgerPurpose.Allocated]
                    : [LedgerPurpose.Reserved], cancellationToken);

            if (operation == LedgerOperation.Release)
            {
                foreach (var address in await inventory.GetOrderIpsAsync(id, cancellationToken))
                    address.Release(id);
            }

            await mediator.Send(new PostReservationLedgerCommand(order, operation, demand,
                now, stock, balances), cancellationToken);
            return TransitionResult(order, targetStatus);
        }, cancellationToken);
    }

    private static OrderCommandRes TransitionResult(Order order, OrderStatus target) =>
        order.Status == target
            ? OrderCommandRes.Success(order)
            : OrderCommandRes.Failure("ORDER_STATE_CONFLICT",
                "The requested action is invalid for the current order state.", order);
}
