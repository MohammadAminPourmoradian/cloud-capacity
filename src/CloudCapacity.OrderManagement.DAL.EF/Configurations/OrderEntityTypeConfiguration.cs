using CloudCapacity.OrderManagement.Core.DAL.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudCapacity.OrderManagement.DAL.EF.Configurations;

public sealed class OrderEntityTypeConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(order => order.Id);
        builder.Property(order => order.CustomerId).HasMaxLength(64);
        builder.Property(order => order.IdempotencyKey).HasMaxLength(128);
        builder.Property(order => order.Region).HasMaxLength(32);
        builder.Property<byte[]>("RowVersion").IsRequired().IsRowVersion();
        builder.Property(order => order.RejectionCode).HasMaxLength(48);
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(order => new { order.CustomerId, order.IdempotencyKey }).IsUnique();
        builder.HasIndex(order => new { order.CustomerId, order.CreatedAt, order.Id });
        builder.HasIndex(order => new { order.Status, order.ExpiresAt });
        builder.HasMany(order => order.Items).WithOne().HasForeignKey(item => item.OrderId);
    }
}
