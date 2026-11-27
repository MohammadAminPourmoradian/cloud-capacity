using CloudCapacity.OrderManagement.Core.DAL.Repository;
using CloudCapacity.OrderManagement.Core.Service.Interface;
using CloudCapacity.OrderManagement.Core.Service.Model;
using MediatR;

namespace CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;

public sealed record ListOrdersQuery(string CustomerId, int Page, int PageSize)
    : IRequest<ListOrdersRes>, ICustomerOrderRequest;

public sealed class ListOrdersRes : ServiceResponse
{
    public List<OrderCommandRes> Orders { get; init; } = [];
}

public sealed class ListOrdersQueryHandler(IOrderRepository repository)
    : IRequestHandler<ListOrdersQuery, ListOrdersRes>
{
    public async Task<ListOrdersRes> Handle(ListOrdersQuery query, CancellationToken cancellationToken)
    {
        var orders = await repository.ListAsync(query.CustomerId, query.Page, query.PageSize, cancellationToken);
        return new() { Orders = orders.Select(OrderCommandRes.Success).ToList() };
    }
}
