using CloudCapacity.OrderManagement.Core.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudCapacity.OrderManagement.DAL.EF.Configurations;

public sealed class IpAddressEntityTypeConfiguration : IEntityTypeConfiguration<IpAddress>
{
    public void Configure(EntityTypeBuilder<IpAddress> builder)
    {
        builder.HasKey(ip => ip.Address);
        builder.Property(ip => ip.Address).HasMaxLength(45);
        builder.Property(ip => ip.Region).HasMaxLength(32);
        builder.Property<byte[]>("RowVersion").IsRequired().IsRowVersion();
        builder.HasIndex(ip => new { ip.Region, ip.OrderId });
        builder.HasIndex(ip => ip.OrderId);
        builder.HasOne<Region>().WithMany().HasForeignKey(ip => ip.Region).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Order>().WithMany().HasForeignKey(ip => ip.OrderId).OnDelete(DeleteBehavior.Restrict);
    }
}
