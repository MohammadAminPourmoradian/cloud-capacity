using CloudCapacity.OrderManagement.Core.DAL;
using CloudCapacity.OrderManagement.Core.Service.Interface;
using CloudCapacity.OrderManagement.Service.CommandHandlers.Orders;
using MediatR;

namespace CloudCapacity.OrderManagement.Service.Behaviors;

public sealed class CustomerOrderLockBehavior<TRequest>(IOrderUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, OrderCommandRes> where TRequest : ICustomerOrderRequest
{
    public Task<OrderCommandRes> Handle(TRequest request, RequestHandlerDelegate<OrderCommandRes> next,
        CancellationToken cancellationToken) =>
        unitOfWork.WithCustomerLockAsync(request.CustomerId,
            () => next(cancellationToken), cancellationToken);
}
