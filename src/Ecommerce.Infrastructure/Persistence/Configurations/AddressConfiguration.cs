using Ecommerce.Domain.Customers;
using Ecommerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("Addresses");

        builder.Property(x => x.Title).HasMaxLength(100);
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Country).HasMaxLength(100).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Area).HasMaxLength(100);
        builder.Property(x => x.Street).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Building).HasMaxLength(100);
        builder.Property(x => x.Floor).HasMaxLength(50);
        builder.Property(x => x.Apartment).HasMaxLength(50);

        builder.HasIndex(x => x.UserId)
            .HasFilter("[IsDefault] = 1 AND [IsDeleted] = 0")
            .IsUnique();

        builder.HasOne(x => x.DeliveryZone).WithMany()
            .HasForeignKey(x => x.DeliveryZoneId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
