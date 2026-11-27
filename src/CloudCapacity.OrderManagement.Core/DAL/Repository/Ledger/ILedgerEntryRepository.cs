using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.Core.DependencyInjection;

namespace CloudCapacity.OrderManagement.Core.DAL.Repository.Ledger;

public interface ILedgerEntryRepository : IScopeLifetime
{
    void Add(LedgerEntry entry);
}
