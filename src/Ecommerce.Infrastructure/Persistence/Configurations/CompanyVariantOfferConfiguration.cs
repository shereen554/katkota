using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class CompanyVariantOfferConfiguration : IEntityTypeConfiguration<CompanyVariantOffer>
{
    private static readonly ValueConverter<DateTime?, DateTime?> AsUtc = new(
        v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    public void Configure(EntityTypeBuilder<CompanyVariantOffer> builder)
    {
        builder.ToTable("CompanyVariantOffers", table =>
        {
            table.HasCheckConstraint("CK_CompanyVariantOffers_Price", "[Price] >= 0");
            table.HasCheckConstraint("CK_CompanyVariantOffers_StockQuantity", "[StockQuantity] >= 0");
            table.HasCheckConstraint("CK_CompanyVariantOffers_DiscountPrice",
                "[DiscountPrice] IS NULL OR ([DiscountPrice] > 0 AND [DiscountPrice] < [Price])");
            table.HasCheckConstraint("CK_CompanyVariantOffers_DiscountPeriod",
                "[DiscountStartsAt] IS NULL OR [DiscountEndsAt] IS NULL OR [DiscountEndsAt] > [DiscountStartsAt]");
        });
        builder.HasKey(x => new { x.CompanyId, x.ProductVariantId });
        builder.HasIndex(x => x.ProductVariantId);
        builder.Property(x => x.Price).HasPrecision(18, 2);
        builder.Property(x => x.DiscountPrice).HasPrecision(18, 2);
        // Discount dates are stored as UTC; mark them UTC when read so APIs serialize them with "Z".
        builder.Property(x => x.DiscountStartsAt).HasColumnType("datetime2").HasConversion(AsUtc);
        builder.Property(x => x.DiscountEndsAt).HasColumnType("datetime2").HasConversion(AsUtc);
        builder.HasOne(x => x.Company).WithMany(x => x.VariantOffers)
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ProductVariant).WithMany(x => x.CompanyOffers)
            .HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
    }
}
