using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;
using Microsoft.EntityFrameworkCore;

namespace CloudCapacity.OrderManagement.DAL.EF.Data;

public static class DemoInventory
{
    public static void Configure(ModelBuilder builder)
    {
        var tehranIps = new[] { "192.0.2.10" };
        var tabrizIps = new[] { "198.51.100.10", "198.51.100.11" };
        builder.Entity<Region>().HasData(new Region("tehran"), new Region("tabriz"));
        builder.Entity<IpAddress>().HasData(
            tehranIps.Select(address => new IpAddress(address, "tehran"))
                .Concat(tabrizIps.Select(address => new IpAddress(address, "tabriz"))));

        AddOpeningEntry(builder, "tehran", Guid.Parse("00000000-0000-4000-8000-000000000001"),
            16, 32_768, 512, tehranIps.Length);
        AddOpeningEntry(builder, "tabriz", Guid.Parse("00000000-0000-4000-8000-000000000002"),
            32, 65_536, 1024, tabrizIps.Length);
    }

    private static void AddOpeningEntry(ModelBuilder builder, string region, Guid id,
        long cpu, long ram, long storage, long ips)
    {
        builder.Entity<LedgerEntry>().HasData(new
        {
            Id = id,
            Operation = LedgerOperation.Opening,
            CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
        });

        var sequence = 0;
        foreach (var (resource, amount) in new[] { (ResourceType.Cpu, cpu), (ResourceType.RamMiB, ram),
                     (ResourceType.StorageGiB, storage), (ResourceType.PublicIp, ips) })
        {
            SeedBalance(LedgerPurpose.Supply, -amount);
            SeedBalance(LedgerPurpose.Available, amount);

            void SeedBalance(LedgerPurpose purpose, long balance)
            {
                builder.Entity<LedgerAccount>().HasData(new
                {
                    Owner = LedgerAccount.SystemOwner,
                    Region = region,
                    Resource = resource,
                    Purpose = purpose,
                    Balance = balance
                });
                builder.Entity<LedgerLine>().HasData(new
                {
                    EntryId = id,
                    Sequence = ++sequence,
                    Owner = LedgerAccount.SystemOwner,
                    Region = region,
                    Resource = resource,
                    Purpose = purpose,
                    Amount = balance,
                    BalanceAfter = balance
                });
            }
        }
    }
}
