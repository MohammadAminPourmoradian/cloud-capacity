using CloudCapacity.OrderManagement.Core.DependencyInjection;
using CloudCapacity.OrderManagement.Core.Service.Model;

namespace CloudCapacity.OrderManagement.Core.Service.Interface;

public interface IReservationRule : ISingletonLifetime
{
    int Priority { get; }
    string? Check(ReservationContext context);
}
