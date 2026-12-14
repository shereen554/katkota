using Ecommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", table =>
        {
            table.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");
        });

        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.GatewayName).HasMaxLength(100);
        builder.Property(x => x.GatewayTransactionId).HasMaxLength(250);

        builder.HasIndex(x => x.OrderId).IsUnique();
        builder.HasIndex(x => x.GatewayTransactionId)
            .HasFilter("[GatewayTransactionId] IS NOT NULL")
            .IsUnique();

        builder.HasOne(x => x.Order)
            .WithOne(x => x.Payment)
            .HasForeignKey<Payment>(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
