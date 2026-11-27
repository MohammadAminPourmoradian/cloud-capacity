using CloudCapacity.OrderManagement.Core.DAL.Repository;
using MediatR;

namespace CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;

public sealed record FindExpiredOrdersQuery(int Limit) : IRequest<List<(Guid Id, string CustomerId)>>;

public sealed class FindExpiredOrdersQueryHandler(IOrderRepository repository)
    : IRequestHandler<FindExpiredOrdersQuery, List<(Guid Id, string CustomerId)>>
{
    public Task<List<(Guid Id, string CustomerId)>> Handle(FindExpiredOrdersQuery query,
        CancellationToken cancellationToken) =>
        repository.FindExpiredAsync(query.Limit, cancellationToken);
}
