using CloudCapacity.OrderManagement.Core.Service.Model;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;
using CloudCapacity.OrderManagement.Core.DAL.Repository.Ledger;
using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.DAL.EF.Context;
using Microsoft.EntityFrameworkCore;

namespace CloudCapacity.OrderManagement.DAL.EF.Context.Repositories.Ledger;

public sealed class LedgerAccountRepository(ApplicationDbContext context) : ILedgerAccountRepository
{
    public async Task<List<LedgerAccount>> GetAccountsAsync(string owner, LedgerPurpose? purpose, CancellationToken cancellationToken) =>
        await context.LedgerAccounts.Where(account => account.Owner == owner &&
            (purpose == null || account.Purpose == purpose)).ToListAsync(cancellationToken);

    public async Task<List<LedgerAccount>> LockAccountsAsync(string owner, List<ReservationDemand> demand,
        List<LedgerPurpose> purposes, CancellationToken cancellationToken)
    {
        var keys = demand.Select(item => (Region: owner == LedgerAccount.SystemOwner
                ? item.Region : LedgerAccount.GlobalRegion, item.Resource))
            .Distinct().OrderBy(key => key.Region, StringComparer.Ordinal).ThenBy(key => key.Resource);
        var accounts = new List<LedgerAccount>();

        foreach (var (region, resource) in keys)
        {
            foreach (var purpose in purposes.Order())
            {
                var account = await context.LedgerAccounts.FromSql($"""
                    SELECT * FROM dbo.LedgerAccounts WITH (UPDLOCK, ROWLOCK)
                    WHERE Owner = {owner} AND Region = {region} AND Resource = {resource.ToString()}
                      AND Purpose = {purpose.ToString()}
                    """).FirstOrDefaultAsync(cancellationToken);
                if (account is not null)
                    accounts.Add(account);
            }
        }

        return accounts;
    }

    public void Add(LedgerAccount account) => context.LedgerAccounts.Add(account);
}
