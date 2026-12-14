using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CartAndOrderCompanyOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing lines have no selected Company offer, so they cannot be mapped safely.
            // Cart and Order APIs did not exist before this migration, so these tables should be empty.
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM dbo.CartItems) OR EXISTS (SELECT 1 FROM dbo.OrderItems) THROW 51002, 'CartItems/OrderItems contain rows without a Company offer. Clear or map them before applying CartAndOrderCompanyOffers.', 1;");

            migrationBuilder.DropIndex(
                name: "IX_CartItems_CartId_ProductVariantId",
                table: "CartItems");

            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "OrderItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CompanyName",
                table: "OrderItems",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "CartItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_CompanyId",
                table: "OrderItems",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_CartId_ProductVariantId_CompanyId",
                table: "CartItems",
                columns: new[] { "CartId", "ProductVariantId", "CompanyId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_CompanyId_ProductVariantId",
                table: "CartItems",
                columns: new[] { "CompanyId", "ProductVariantId" });

            migrationBuilder.AddForeignKey(
                name: "FK_CartItems_CompanyVariantOffers_CompanyId_ProductVariantId",
                table: "CartItems",
                columns: new[] { "CompanyId", "ProductVariantId" },
                principalTable: "CompanyVariantOffers",
                principalColumns: new[] { "CompanyId", "ProductVariantId" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_Companies_CompanyId",
                table: "OrderItems",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CartItems_CompanyVariantOffers_CompanyId_ProductVariantId",
                table: "CartItems");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_Companies_CompanyId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_CompanyId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_CartItems_CartId_ProductVariantId_CompanyId",
                table: "CartItems");

            migrationBuilder.DropIndex(
                name: "IX_CartItems_CompanyId_ProductVariantId",
                table: "CartItems");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "CompanyName",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "CartItems");

            migrationBuilder.CreateIndex(
                name: "IX_CartItems_CartId_ProductVariantId",
                table: "CartItems",
                columns: new[] { "CartId", "ProductVariantId" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }
    }
}
