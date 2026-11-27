using CloudCapacity.OrderManagement.Core.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudCapacity.OrderManagement.DAL.EF.Configurations;

public sealed class OrderItemEntityTypeConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.HasKey(item => new { item.OrderId, item.Position });
        builder.Property(item => item.LegacyRegion).HasColumnName("Region").HasMaxLength(32);
    }
}
