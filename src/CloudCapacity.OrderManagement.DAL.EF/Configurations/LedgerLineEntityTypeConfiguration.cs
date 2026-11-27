using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudCapacity.OrderManagement.DAL.EF.Configurations;

public sealed class LedgerLineEntityTypeConfiguration : IEntityTypeConfiguration<LedgerLine>
{
    public void Configure(EntityTypeBuilder<LedgerLine> builder)
    {
        builder.HasKey(line => new { line.EntryId, line.Sequence });
        builder.Property(line => line.Owner).HasMaxLength(64);
        builder.Property(line => line.Region).HasMaxLength(32);
        builder.Property(line => line.Resource).HasConversion<string>().HasMaxLength(16);
        builder.Property(line => line.Purpose).HasConversion<string>().HasMaxLength(16);
        builder.HasOne<LedgerAccount>().WithMany()
            .HasForeignKey(line => new { line.Owner, line.Region, line.Resource, line.Purpose })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
