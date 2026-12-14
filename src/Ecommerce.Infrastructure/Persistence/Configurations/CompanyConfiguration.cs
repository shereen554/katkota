using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies", t => t.HasCheckConstraint("CK_Companies_PreparationDays", "[PreparationDays] BETWEEN 0 AND 60"));

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.LogoUrl).HasMaxLength(1000);
        builder.Property(x => x.Website).HasMaxLength(500);

        builder.HasIndex(x => x.Name)
            .HasFilter("[IsDeleted] = 0")
            .IsUnique();
    }
}
