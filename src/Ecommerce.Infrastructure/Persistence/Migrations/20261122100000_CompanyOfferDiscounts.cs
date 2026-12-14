using System;
using Ecommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations;

/// <summary>Optional Company discount per Variant offer: discounted price plus optional UTC start/end.</summary>
[DbContext(typeof(EcommerceDbContext))]
[Migration("20261122100000_CompanyOfferDiscounts")]
public partial class CompanyOfferDiscounts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>("DiscountPrice", "CompanyVariantOffers",
            type: "decimal(18,2)", precision: 18, scale: 2, nullable: true);
        migrationBuilder.AddColumn<DateTime>("DiscountStartsAt", "CompanyVariantOffers",
            type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<DateTime>("DiscountEndsAt", "CompanyVariantOffers",
            type: "datetime2", nullable: true);
        migrationBuilder.AddCheckConstraint("CK_CompanyVariantOffers_DiscountPrice", "CompanyVariantOffers",
            "[DiscountPrice] IS NULL OR ([DiscountPrice] > 0 AND [DiscountPrice] < [Price])");
        migrationBuilder.AddCheckConstraint("CK_CompanyVariantOffers_DiscountPeriod", "CompanyVariantOffers",
            "[DiscountStartsAt] IS NULL OR [DiscountEndsAt] IS NULL OR [DiscountEndsAt] > [DiscountStartsAt]");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint("CK_CompanyVariantOffers_DiscountPeriod", "CompanyVariantOffers");
        migrationBuilder.DropCheckConstraint("CK_CompanyVariantOffers_DiscountPrice", "CompanyVariantOffers");
        migrationBuilder.DropColumn("DiscountEndsAt", "CompanyVariantOffers");
        migrationBuilder.DropColumn("DiscountStartsAt", "CompanyVariantOffers");
        migrationBuilder.DropColumn("DiscountPrice", "CompanyVariantOffers");
    }
}
