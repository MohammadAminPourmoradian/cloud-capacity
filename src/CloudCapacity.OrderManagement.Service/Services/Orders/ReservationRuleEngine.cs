using CloudCapacity.OrderManagement.Core.Service.Interface;
using CloudCapacity.OrderManagement.Core.Service.Model;

namespace CloudCapacity.OrderManagement.Service.Services.Orders;

public sealed class ReservationRuleEngine(IEnumerable<IReservationRule> rules)
{
    private readonly IReservationRule[] _rules = rules.OrderBy(rule => rule.Priority).ToArray();

    public string? Check(ReservationContext context)
    {
        foreach (var rule in _rules)
        {
            var failure = rule.Check(context);
            if (failure is not null)
                return failure;
        }

        return null;
    }
}

public sealed class SufficientCapacityRule : IReservationRule
{
    public int Priority => 10;

    public string? Check(ReservationContext context) => context.Demand.Any(item =>
        context.Available.GetValueOrDefault((item.Region, item.Resource)) < item.Amount)
            ? "CAPACITY_UNAVAILABLE"
            : null;
}

public sealed class CustomerQuotaRule : IReservationRule
{
    public int Priority => 20;

    public string? Check(ReservationContext context)
    {
        foreach (var item in context.Demand)
        {
            var resource = item.Resource;
            var limit = context.Limits.For(resource);
            var used = context.Used.GetValueOrDefault(resource);
            var remaining = limit - used;
            var requested = item.Amount;

            if (remaining < requested)
                return "CUSTOMER_QUOTA_EXCEEDED";
        }

        return null;
    }
}
