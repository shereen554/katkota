using Ecommerce.Domain.Carts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Infrastructure.Persistence.Configurations;

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("CartItems", table =>
        {
            table.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0");
        });

        // Same Variant from another Company is a separate line; re-adding the same offer updates quantity.
        builder.HasIndex(x => new { x.CartId, x.ProductVariantId, x.CompanyId })
            .HasFilter("[IsDeleted] = 0")
            .IsUnique();

        builder.HasOne(x => x.Cart)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        // A cart line must point at an existing Company offer (which also identifies the Variant).
        // Removing the offer removes it from carts.
        builder.HasOne(x => x.Offer)
            .WithMany(x => x.CartItems)
            .HasForeignKey(x => new { x.CompanyId, x.ProductVariantId })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
