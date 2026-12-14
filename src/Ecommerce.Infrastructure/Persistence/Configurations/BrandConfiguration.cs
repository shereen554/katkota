using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands");

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(200)
            .HasComputedColumnSql("UPPER(LTRIM(RTRIM([Name])))", stored: true);
        builder.Property(x => x.LogoUrl).HasMaxLength(1000);

        builder.HasIndex(x => x.NormalizedName)
            .HasFilter("[IsDeleted] = 0")
            .IsUnique();
    }
}
