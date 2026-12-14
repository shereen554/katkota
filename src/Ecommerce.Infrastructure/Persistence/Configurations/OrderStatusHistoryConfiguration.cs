using Ecommerce.Domain.Orders;
using Ecommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("OrderStatusHistory", table =>
        {
            // Either an Order status change, or a Shipment status change for a specific Shipment.
            table.HasCheckConstraint("CK_OrderStatusHistory_Kind",
                "([OrderStatus] IS NOT NULL AND [ShipmentStatus] IS NULL AND [ShipmentId] IS NULL) OR " +
                "([OrderStatus] IS NULL AND [ShipmentStatus] IS NOT NULL AND [ShipmentId] IS NOT NULL)");
        });
        builder.Property(x => x.Note).HasMaxLength(1000);
        UtcDates.MarkUtc(builder);

        builder.HasIndex(x => new { x.OrderId, x.CreatedAt });
        builder.HasIndex(x => x.ShipmentId);

        builder.HasOne(x => x.Order).WithMany(x => x.StatusHistory)
            .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        // NO ACTION avoids a second cascade path from Orders; history rows go with their Order.
        builder.HasOne(x => x.Shipment).WithMany()
            .HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
