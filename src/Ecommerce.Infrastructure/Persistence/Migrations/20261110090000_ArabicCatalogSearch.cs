using Ecommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(EcommerceDbContext))]
[Migration("20261110090000_ArabicCatalogSearch")]
public partial class ArabicCatalogSearch : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("SearchName", "Categories", type: "nvarchar(200)", maxLength: 200,
            nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>("SearchName", "Products", type: "nvarchar(250)", maxLength: 250,
            nullable: false, defaultValue: "");

        var expression = "[Name]";
        foreach (var (from, to) in new[]
        {
            ("أ", "ا"), ("إ", "ا"), ("آ", "ا"), ("ٱ", "ا"), ("ى", "ي"), ("ـ", "")
        })
            expression = $"REPLACE({expression}, N'{from}', N'{to}')";
        for (var code = 0x064B; code <= 0x065F; code++)
            expression = $"REPLACE({expression}, NCHAR({code}), N'')";
        expression = $"REPLACE({expression}, NCHAR(1648), N'')";

        migrationBuilder.Sql($"UPDATE [Categories] SET [SearchName] = LOWER({expression})");
        migrationBuilder.Sql($"UPDATE [Products] SET [SearchName] = LOWER({expression})");

        migrationBuilder.CreateIndex("IX_Categories_SearchName", "Categories", "SearchName",
            filter: "[IsDeleted] = 0");
        migrationBuilder.CreateIndex("IX_Products_SearchName", "Products", "SearchName",
            filter: "[IsDeleted] = 0");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_Categories_SearchName", "Categories");
        migrationBuilder.DropIndex("IX_Products_SearchName", "Products");
        migrationBuilder.DropColumn("SearchName", "Categories");
        migrationBuilder.DropColumn("SearchName", "Products");
    }
}
