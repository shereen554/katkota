using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OfferOutOfStockSince : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OutOfStockSince",
                table: "CompanyVariantOffers",
                type: "datetime2",
                nullable: true);

            // The real time existing offers ran out is unknown: start their period now, so they are shown as
            // unavailable for the configured period instead of disappearing at once.
            migrationBuilder.Sql(
                "UPDATE CompanyVariantOffers SET OutOfStockSince = SYSUTCDATETIME() WHERE StockQuantity = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OutOfStockSince",
                table: "CompanyVariantOffers");
        }
    }
}
