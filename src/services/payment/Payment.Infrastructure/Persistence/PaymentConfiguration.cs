using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain;

namespace Payment.Infrastructure.Persistence;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(payment => payment.Id);
        builder.Property(payment => payment.OrderId).IsRequired();
        builder.Property(payment => payment.UserId).IsRequired();
        builder.Property(payment => payment.Amount).HasPrecision(12, 2).IsRequired();
        builder.Property(payment => payment.Currency).HasMaxLength(3).IsRequired();
        builder.Property(payment => payment.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(payment => payment.FailureReason).HasMaxLength(PaymentTransaction.MaxFailureReasonLength);
        builder.Property(payment => payment.ProcessedAt).IsRequired();

        // One payment per order: the database-level idempotency guarantee.
        builder.HasIndex(payment => payment.OrderId).IsUnique();
    }
}
