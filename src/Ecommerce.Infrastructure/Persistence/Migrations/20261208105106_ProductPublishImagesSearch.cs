using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProductPublishImagesSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPublished",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishedAt",
                table: "Products",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AltText",
                table: "ProductImages",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            // Products already on sale stay visible: new products start unpublished, existing active ones are published.
            migrationBuilder.Sql(
                "UPDATE Products SET IsPublished = 1, PublishedAt = SYSUTCDATETIME() WHERE IsActive = 1 AND IsDeleted = 0;");

            // At most one main image per product (required by the unique index below): keep the first one.
            migrationBuilder.Sql(@"
WITH ranked AS (
    SELECT IsMain, ROW_NUMBER() OVER (PARTITION BY ProductId ORDER BY SortOrder, CreatedAt, Id) AS n
    FROM ProductImages WHERE IsMain = 1 AND IsDeleted = 0)
UPDATE ranked SET IsMain = 0 WHERE n > 1;");

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsPublished",
                table: "Products",
                column: "IsPublished");

            migrationBuilder.CreateIndex(
                name: "IX_ProductImages_ProductId_Main",
                table: "ProductImages",
                column: "ProductId",
                unique: true,
                filter: "[IsMain] = 1 AND [IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_IsPublished",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_ProductImages_ProductId_Main",
                table: "ProductImages");

            migrationBuilder.DropColumn(
                name: "IsPublished",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PublishedAt",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "AltText",
                table: "ProductImages");
        }
    }
}
