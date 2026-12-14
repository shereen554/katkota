using Ecommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(EcommerceDbContext))]
[Migration("20261116100000_CompanyAccountsAndOffers")]
public partial class CompanyAccountsAndOffers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CompanyUsers",
            columns: table => new
            {
                CompanyId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyUsers", x => new { x.CompanyId, x.UserId });
                table.ForeignKey("FK_CompanyUsers_Companies_CompanyId", x => x.CompanyId,
                    "Companies", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_CompanyUsers_AspNetUsers_UserId", x => x.UserId,
                    "AspNetUsers", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_CompanyUsers_UserId", "CompanyUsers", "UserId");

        migrationBuilder.CreateTable(
            name: "CompanyVariantOffers",
            columns: table => new
            {
                CompanyId = table.Column<int>(type: "int", nullable: false),
                ProductVariantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                StockQuantity = table.Column<int>(type: "int", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyVariantOffers", x => new { x.CompanyId, x.ProductVariantId });
                table.CheckConstraint("CK_CompanyVariantOffers_Price", "[Price] >= 0");
                table.CheckConstraint("CK_CompanyVariantOffers_StockQuantity", "[StockQuantity] >= 0");
                table.ForeignKey("FK_CompanyVariantOffers_Companies_CompanyId", x => x.CompanyId,
                    "Companies", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_CompanyVariantOffers_ProductVariants_ProductVariantId", x => x.ProductVariantId,
                    "ProductVariants", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_CompanyVariantOffers_ProductVariantId", "CompanyVariantOffers", "ProductVariantId");
        migrationBuilder.Sql("""
            INSERT dbo.CompanyVariantOffers (CompanyId, ProductVariantId, Price, StockQuantity, IsActive)
            SELECT cb.CompanyId, v.Id, v.Price, v.StockQuantity, v.IsActive
            FROM dbo.CompanyBrands cb
            JOIN dbo.Products p ON p.BrandId = cb.BrandId AND p.IsDeleted = 0
            JOIN dbo.ProductVariants v ON v.ProductId = p.Id AND v.IsDeleted = 0;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("CompanyVariantOffers");
        migrationBuilder.DropTable("CompanyUsers");
    }
}
