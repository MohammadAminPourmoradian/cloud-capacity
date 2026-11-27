using CloudCapacity.OrderManagement.Core.DAL.Repository.Ledger;
using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.DAL.EF.Context;

namespace CloudCapacity.OrderManagement.DAL.EF.Context.Repositories.Ledger;

public sealed class LedgerEntryRepository(ApplicationDbContext context) : ILedgerEntryRepository
{
    public void Add(LedgerEntry entry) => context.LedgerEntries.Add(entry);
}
