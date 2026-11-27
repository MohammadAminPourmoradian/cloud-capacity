using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;

namespace CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;

public sealed class LedgerLine
{
    private LedgerLine() { }

    public LedgerLine(Guid entryId, int sequence, LedgerAccount account, long amount)
    {
        EntryId = entryId;
        Sequence = sequence;
        Owner = account.Owner;
        Region = account.Region;
        Resource = account.Resource;
        Purpose = account.Purpose;
        Amount = amount;
        BalanceAfter = account.Balance;
    }

    public Guid EntryId { get; private set; }
    public int Sequence { get; private set; }
    public string Owner { get; private set; } = null!;
    public string Region { get; private set; } = null!;
    public ResourceType Resource { get; private set; }
    public LedgerPurpose Purpose { get; private set; }
    public long Amount { get; private set; }
    public long BalanceAfter { get; private set; }
}
