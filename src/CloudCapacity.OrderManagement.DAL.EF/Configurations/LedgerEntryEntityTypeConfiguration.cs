using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudCapacity.OrderManagement.DAL.EF.Configurations;

public sealed class LedgerEntryEntityTypeConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Operation).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(entry => new { entry.OrderId, entry.Operation }).IsUnique();
        builder.HasOne<Order>().WithMany().HasForeignKey(entry => entry.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(entry => entry.Lines).WithOne().HasForeignKey(line => line.EntryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
