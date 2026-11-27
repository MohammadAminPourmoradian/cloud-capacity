using CloudCapacity.OrderManagement.Core.Service.Model;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;
using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.Core.DependencyInjection;

namespace CloudCapacity.OrderManagement.Core.DAL.Repository.Ledger;

public interface ILedgerAccountRepository : IScopeLifetime
{
    Task<List<LedgerAccount>> GetAccountsAsync(string owner, LedgerPurpose? purpose, CancellationToken cancellationToken);
    Task<List<LedgerAccount>> LockAccountsAsync(string owner, List<ReservationDemand> demand,
        List<LedgerPurpose> purposes, CancellationToken cancellationToken);
    void Add(LedgerAccount account);
}
