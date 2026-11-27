using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudCapacity.OrderManagement.DAL.EF.Configurations;

public sealed class LedgerAccountEntityTypeConfiguration : IEntityTypeConfiguration<LedgerAccount>
{
    public void Configure(EntityTypeBuilder<LedgerAccount> builder)
    {
        builder.ToTable("LedgerAccounts", table =>
        {
            table.HasCheckConstraint("CK_LedgerAccount_Balance", """ "Balance" >= 0 OR "Purpose" = 'Supply' """);
            table.HasCheckConstraint("CK_LedgerAccount_Region",
                "([Owner] = N'$system' AND [Region] <> N'') OR ([Owner] <> N'$system' AND [Region] = N'')");
        });
        builder.HasKey(account => new { account.Owner, account.Region, account.Resource, account.Purpose });
        builder.Property(account => account.Owner).HasMaxLength(64);
        builder.Property(account => account.Region).HasMaxLength(32);
        builder.Property(account => account.Resource).HasConversion<string>().HasMaxLength(16);
        builder.Property(account => account.Purpose).HasConversion<string>().HasMaxLength(16);
        builder.Property<byte[]>("RowVersion").IsRequired().IsRowVersion();
    }
}
