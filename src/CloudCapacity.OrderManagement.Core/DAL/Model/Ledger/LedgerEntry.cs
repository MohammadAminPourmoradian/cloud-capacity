using CloudCapacity.OrderManagement.Core.Enum.Ledger;

namespace CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;

public sealed class LedgerEntry
{
    private LedgerEntry() { }

    public LedgerEntry(Guid? orderId, LedgerOperation operation, DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        Operation = operation;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid? OrderId { get; private set; }
    public LedgerOperation Operation { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public List<LedgerLine> Lines { get; private set; } = [];

    public void Transfer(LedgerAccount from, LedgerAccount to, long amount)
    {
        if (amount <= 0 || from.Resource != to.Resource || from == to ||
            (from.Region != LedgerAccount.GlobalRegion && to.Region != LedgerAccount.GlobalRegion &&
             from.Region != to.Region))
            throw new InvalidOperationException("Invalid ledger transfer.");

        from.Apply(-amount);
        to.Apply(amount);
        Lines.Add(new LedgerLine(Id, Lines.Count + 1, from, -amount));
        Lines.Add(new LedgerLine(Id, Lines.Count + 1, to, amount));
    }
}
