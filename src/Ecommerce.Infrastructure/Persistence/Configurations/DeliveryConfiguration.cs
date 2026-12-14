using Ecommerce.Domain.Delivery;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class DeliveryZoneConfiguration : IEntityTypeConfiguration<DeliveryZone>
{
    public void Configure(EntityTypeBuilder<DeliveryZone> builder)
    {
        builder.ToTable("DeliveryZones", t => t.HasCheckConstraint("CK_DeliveryZones_Fee", "[Fee] >= 0"));
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Fee).HasPrecision(18, 2);
        UtcDates.MarkUtc(builder);
        builder.HasIndex(x => x.Name).HasFilter("[IsDeleted] = 0").IsUnique();
    }
}

public sealed class DeliverySettingsConfiguration : IEntityTypeConfiguration<DeliverySettings>
{
    public void Configure(EntityTypeBuilder<DeliverySettings> builder)
    {
        builder.ToTable("DeliverySettings", t =>
        {
            t.HasCheckConstraint("CK_DeliverySettings_Singleton", "[Id] = 1");
            t.HasCheckConstraint("CK_DeliverySettings_Threshold", "[FreeDeliveryThreshold] IS NULL OR [FreeDeliveryThreshold] > 0");
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.FreeDeliveryThreshold).HasPrecision(18, 2);
        UtcDates.MarkUtc(builder);
        // Free delivery starts switched off.
        builder.HasData(new DeliverySettings { Id = DeliverySettings.SingletonId });
    }
}
