using Ecommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("Shipments");
        builder.Property(x => x.CarrierName).HasMaxLength(200);
        builder.Property(x => x.TrackingNumber).HasMaxLength(200);
        builder.Property(x => x.Reference).HasMaxLength(60).IsRequired();
        builder.Property(x => x.DelayNote).HasMaxLength(1000);
        builder.Ignore(x => x.IsOpen);
        UtcDates.MarkUtc(builder);
        builder.HasIndex(x => x.Reference).IsUnique();
        builder.HasIndex(x => new { x.Status, x.DueAt });

        // One part per Company per Order.
        builder.HasIndex(x => new { x.OrderId, x.CompanyId }).HasFilter("[IsDeleted] = 0").IsUnique();
        // Part lists are newest first (all, or one Company's); the late list reads open parts by due date.
        builder.HasIndex(x => new { x.CompanyId, x.CreatedAt, x.Reference }).IsDescending(false, true, false);
        builder.HasIndex(x => new { x.CreatedAt, x.Reference }).IsDescending(true, false);
        // Open parts only (Pending, Preparing, SentToWarehouse), in the late list's order.
        builder.HasIndex(x => new { x.DueAt, x.Reference }, "IX_Shipments_Open_DueAt")
            .HasFilter("[Status] IN (1, 2, 3) AND [IsDeleted] = 0")
            .IncludeProperties(x => new { x.OrderId, x.CompanyId });
        builder.HasIndex(x => x.TrackingNumber);

        builder.HasOne(x => x.Order).WithMany(x => x.Shipments)
            .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Company).WithMany()
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}
