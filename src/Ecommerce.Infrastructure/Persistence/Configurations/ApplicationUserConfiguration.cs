using Ecommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(x => x.FullName).HasMaxLength(ApplicationUser.MaxFullNameLength).IsRequired();
        // 150 (name) + 1 + 256 (email) characters.
        builder.Property(x => x.SearchName).HasMaxLength(407)
            .HasComputedColumnSql("CAST(" + SearchNormalization.Sql("[FullName] + N' ' + ISNULL([Email], N'')") +
                " AS nvarchar(407)) COLLATE " + SearchNormalization.Collation, stored: true);
        // The Admin user list is sorted by name then email; SearchName is included so a search page reads only
        // this index, and the count reads the narrow SearchName index.
        builder.HasIndex(x => new { x.FullName, x.Email }).IncludeProperties(x => x.SearchName);
        builder.HasIndex(x => x.SearchName);
    }
}
