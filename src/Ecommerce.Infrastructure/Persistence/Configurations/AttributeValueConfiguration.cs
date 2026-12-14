using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class AttributeValueConfiguration : IEntityTypeConfiguration<AttributeValue>
{
    public void Configure(EntityTypeBuilder<AttributeValue> builder)
    {
        builder.ToTable("AttributeValues");

        builder.Property(x => x.Value).HasMaxLength(150).IsRequired();

        builder.HasIndex(x => new { x.AttributeDefinitionId, x.Value })
            .HasFilter("[IsDeleted] = 0")
            .IsUnique();

        builder.HasOne(x => x.AttributeDefinition)
            .WithMany(x => x.Values)
            .HasForeignKey(x => x.AttributeDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
