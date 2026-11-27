using CloudCapacity.OrderManagement.Core.DependencyInjection;
using CloudCapacity.OrderManagement.Core.Service.Model;

namespace CloudCapacity.OrderManagement.Core.Service.Interface;

public interface ICustomerLimitsClient : IScopeLifetime
{
    Task<CustomerLimits?> GetAsync(string customerId, CancellationToken cancellationToken);
}
