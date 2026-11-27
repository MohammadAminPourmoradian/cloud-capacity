using CloudCapacity.OrderManagement.Core.DAL.Repository;
using CloudCapacity.OrderManagement.Core.Service.Interface;
using MediatR;

namespace CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;

public sealed record GetOrderQuery(string CustomerId, Guid Id)
    : IRequest<OrderCommandRes>, ICustomerOrderRequest;

public sealed class GetOrderQueryHandler(IOrderRepository repository)
    : IRequestHandler<GetOrderQuery, OrderCommandRes>
{
    public async Task<OrderCommandRes> Handle(GetOrderQuery query, CancellationToken cancellationToken)
    {
        var order = await repository.FindNoTrackingAsync(query.CustomerId, query.Id, cancellationToken);
        return order is null
            ? OrderCommandRes.Failure("ORDER_NOT_FOUND", "Order was not found.")
            : OrderCommandRes.Success(order);
    }
}
