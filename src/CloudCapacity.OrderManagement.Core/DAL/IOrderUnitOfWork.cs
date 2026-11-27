namespace CloudCapacity.OrderManagement.Core.DAL;

public interface IOrderUnitOfWork
{
    Task<T> WithCustomerLockAsync<T>(string customerId, Func<Task<T>> action, CancellationToken cancellationToken);
    Task<T> ExecuteTransactionalAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken);
}
