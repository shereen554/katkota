using Ecommerce.Domain.Orders;
using Ecommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", table =>
        {
            table.HasCheckConstraint("CK_Orders_Subtotal", "[Subtotal] >= 0");
            table.HasCheckConstraint("CK_Orders_ShippingCost", "[ShippingCost] >= 0");
            table.HasCheckConstraint("CK_Orders_Total", "[Total] >= 0");
        });

        builder.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.CarrierName).HasMaxLength(200);
        builder.Property(x => x.TrackingNumber).HasMaxLength(200);
        UtcDates.MarkUtc(builder);

        builder.Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Property(x => x.ShippingCost).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);

        builder.HasIndex(x => x.OrderNumber).IsUnique();
        // Lists are newest first: a Customer's Orders, the Admin list (all or by status). Id breaks ties.
        builder.HasIndex(x => new { x.UserId, x.CreatedAt, x.Id }).IsDescending(false, true, true);
        builder.HasIndex(x => new { x.Status, x.CreatedAt, x.Id }).IsDescending(false, true, true);
        // OrderNumber is included so the Admin search by order number reads only this index.
        builder.HasIndex(x => new { x.CreatedAt, x.Id }).IsDescending(true, true)
            .IncludeProperties(x => x.OrderNumber);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
