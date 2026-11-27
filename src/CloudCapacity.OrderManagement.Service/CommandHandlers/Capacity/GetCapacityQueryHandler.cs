using CloudCapacity.OrderManagement.Core.DAL.Repository.Ledger;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;
using MediatR;

namespace CloudCapacity.OrderManagement.Service.CommandHandlers.Capacity;

public sealed record GetCapacityQuery(string Region) : IRequest<List<RegionCapacity>>;

public sealed record RegionCapacity(string Region, Dictionary<ResourceType, long> Available);

public sealed class GetCapacityQueryHandler(ILedgerAccountRepository accounts)
    : IRequestHandler<GetCapacityQuery, List<RegionCapacity>>
{
    public async Task<List<RegionCapacity>> Handle(GetCapacityQuery query,
        CancellationToken cancellationToken)
    {
        var region = query.Region.Trim().ToLowerInvariant();
        var stock = await accounts.GetAccountsAsync(LedgerAccount.SystemOwner, LedgerPurpose.Available, cancellationToken);

        return stock.Where(account => account.Region == region)
            .GroupBy(account => account.Region)
            .Select(group => new RegionCapacity(group.Key,
                group.ToDictionary(account => account.Resource, account => account.Balance)))
            .ToList();
    }
}
