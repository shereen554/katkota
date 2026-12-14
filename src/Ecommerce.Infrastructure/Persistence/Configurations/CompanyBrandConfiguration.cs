using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class CompanyBrandConfiguration : IEntityTypeConfiguration<CompanyBrand>
{
    public void Configure(EntityTypeBuilder<CompanyBrand> builder)
    {
        builder.ToTable("CompanyBrands");
        builder.HasKey(x => new { x.CompanyId, x.BrandId });
        builder.HasIndex(x => x.BrandId);
        builder.HasOne(x => x.Company).WithMany(x => x.CompanyBrands)
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Brand).WithMany(x => x.CompanyBrands)
            .HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
    }
}
