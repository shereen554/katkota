using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages");

        builder.Property(x => x.ImageUrl).HasMaxLength(1000).IsRequired();

        builder.Property(x => x.AltText).HasMaxLength(300);

        builder.HasIndex(x => x.ProductId);
        // At most one main image per product.
        builder.HasIndex(x => x.ProductId, "IX_ProductImages_ProductId_Main").IsUnique()
            .HasFilter("[IsMain] = 1 AND [IsDeleted] = 0");
        builder.HasIndex(x => x.ProductVariantId);

        builder.HasOne(x => x.Product)
            .WithMany(x => x.Images)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ProductVariant)
            .WithMany(x => x.Images)
            .HasForeignKey(x => x.ProductVariantId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
