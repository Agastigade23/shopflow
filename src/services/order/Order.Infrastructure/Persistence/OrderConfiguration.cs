using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Order.Domain;

namespace Order.Infrastructure.Persistence;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order.Domain.Order>
{
    public void Configure(EntityTypeBuilder<Order.Domain.Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.UserId).IsRequired();
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(order => order.Total).HasPrecision(12, 2).IsRequired();
        builder.Property(order => order.Currency).HasMaxLength(3).IsRequired();
        builder.Property(order => order.CreatedAt).IsRequired();
        builder.Property(order => order.FailureReason).HasMaxLength(500);
        builder.HasIndex(order => new { order.UserId, order.CreatedAt });

        builder.OwnsOne(order => order.ShippingAddress, address =>
        {
            address.Property(value => value.Name).HasColumnName("ShippingName").HasMaxLength(200);
            address.Property(value => value.AddressLine1).HasColumnName("ShippingAddressLine1").HasMaxLength(200);
            address.Property(value => value.AddressLine2).HasColumnName("ShippingAddressLine2").HasMaxLength(200);
            address.Property(value => value.City).HasColumnName("ShippingCity").HasMaxLength(100);
            address.Property(value => value.Region).HasColumnName("ShippingRegion").HasMaxLength(100);
            address.Property(value => value.PostalCode).HasColumnName("ShippingPostalCode").HasMaxLength(32);
            address.Property(value => value.Country).HasColumnName("ShippingCountry").HasMaxLength(100);
        });
        builder.Navigation(order => order.ShippingAddress).IsRequired();

        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
