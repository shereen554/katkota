using Ecommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(EcommerceDbContext))]
[Migration("20261116110000_OptionalProductBrand")]
public partial class OptionalProductBrand : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AlterColumn<int>("BrandId", "Products", type: "int", nullable: true,
            oldClrType: typeof(int), oldType: "int");

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM dbo.Products WHERE BrandId IS NULL) THROW 51001, 'Assign Brands before reverting optional Brand migration.', 1;");
        migrationBuilder.AlterColumn<int>("BrandId", "Products", type: "int", nullable: false,
            oldClrType: typeof(int), oldType: "int", oldNullable: true);
    }
}
