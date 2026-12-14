using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.Property(x => x.Name).HasMaxLength(250).IsRequired();
        builder.Property(x => x.SearchName).HasMaxLength(250).IsRequired().UseCollation(SearchNormalization.Collation);
        builder.HasIndex(x => x.SearchName).HasFilter("[IsDeleted] = 0");
        builder.Property(x => x.Slug).HasMaxLength(280).IsRequired();
        builder.Property(x => x.ShortDescription).HasMaxLength(1000);

        builder.HasIndex(x => x.Slug)
            .HasFilter("[IsDeleted] = 0")
            .IsUnique();

        builder.HasIndex(x => x.IsPublished);
        builder.HasIndex(x => x.BrandId);
        builder.HasIndex(x => x.CategoryId);
        // The Admin product list is sorted by name and ID; with the included columns a search page and its category
        // filter read only this index.
        builder.HasIndex(x => new { x.Name, x.Id })
            .IncludeProperties(x => new { x.SearchName, x.CategoryId, x.IsDeleted });

        builder.HasOne(x => x.Brand)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Category)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
