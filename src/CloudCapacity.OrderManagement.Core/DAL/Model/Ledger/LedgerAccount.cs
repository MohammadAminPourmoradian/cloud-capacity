using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;

namespace CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;

public sealed class LedgerAccount
{
    public const string SystemOwner = "$system";
    public const string GlobalRegion = "";

    private LedgerAccount() { }

    public LedgerAccount(string owner, string region, ResourceType resource, LedgerPurpose purpose)
    {
        Owner = owner;
        Region = region;
        Resource = resource;
        Purpose = purpose;
    }

    public string Owner { get; private set; } = null!;
    public string Region { get; private set; } = null!;
    public ResourceType Resource { get; private set; }
    public LedgerPurpose Purpose { get; private set; }
    public long Balance { get; private set; }

    public void Apply(long amount)
    {
        var next = checked(Balance + amount);
        if (next < 0 && Purpose != LedgerPurpose.Supply)
            throw new InvalidOperationException("Ledger account balance cannot be negative.");

        Balance = next;
    }
}
