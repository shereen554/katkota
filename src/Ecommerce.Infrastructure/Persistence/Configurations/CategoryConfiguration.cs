using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.SearchName).HasMaxLength(200).IsRequired().UseCollation(SearchNormalization.Collation);
        builder.HasIndex(x => x.SearchName).HasFilter("[IsDeleted] = 0");
        builder.Property(x => x.Slug).HasMaxLength(220).IsRequired();
        builder.Property(x => x.ImageUrl).HasMaxLength(1000);

        builder.HasIndex(x => x.Slug)
            .HasFilter("[IsDeleted] = 0")
            .IsUnique();

        builder.HasOne(x => x.ParentCategory)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
