using Ecommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems", table =>
        {
            table.HasCheckConstraint("CK_OrderItems_UnitPrice", "[UnitPrice] >= 0");
            table.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
            table.HasCheckConstraint("CK_OrderItems_Total", "[Total] >= 0");
            table.HasCheckConstraint("CK_OrderItems_OriginalUnitPrice",
                "[OriginalUnitPrice] IS NULL OR [OriginalUnitPrice] > [UnitPrice]");
        });

        builder.Property(x => x.ProductName).HasMaxLength(250).IsRequired();
        builder.Property(x => x.VariantDescription).HasMaxLength(500);
        builder.Property(x => x.Sku).HasMaxLength(100).IsRequired();
        builder.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ProblemNote).HasMaxLength(1000);
        UtcDates.MarkUtc(builder);

        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.OriginalUnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);

        builder.HasIndex(x => x.OrderId);
        builder.HasIndex(x => x.ProductVariantId);
        builder.HasIndex(x => x.CompanyId);

        builder.HasOne(x => x.Order)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ProductVariant)
            .WithMany(x => x.OrderItems)
            .HasForeignKey(x => x.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Not linked to the offer: offers may be removed, but order history must remain.
        builder.HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
