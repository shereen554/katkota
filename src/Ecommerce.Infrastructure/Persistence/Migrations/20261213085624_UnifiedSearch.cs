using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UnifiedSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The API already limits names to 150 characters; trim any older longer name so the column can shrink.
            migrationBuilder.Sql("UPDATE [AspNetUsers] SET [FullName] = LEFT([FullName], 150) WHERE LEN([FullName]) > 150;");

            migrationBuilder.DropIndex(
                name: "IX_Products_Name_Id",
                table: "Products");

            migrationBuilder.AlterColumn<string>(
                name: "SearchName",
                table: "Products",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                collation: "Latin1_General_100_BIN2",
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<string>(
                name: "SearchName",
                table: "Categories",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                collation: "Latin1_General_100_BIN2",
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                table: "AspNetUsers",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "SearchName",
                table: "AspNetUsers",
                type: "nvarchar(407)",
                maxLength: 407,
                nullable: false,
                computedColumnSql: "CAST(LOWER(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(([FullName] + N' ' + ISNULL([Email], N'')) COLLATE Latin1_General_100_BIN2, NCHAR(1571), NCHAR(1575)), NCHAR(1573), NCHAR(1575)), NCHAR(1570), NCHAR(1575)), NCHAR(1649), NCHAR(1575)), NCHAR(1609), NCHAR(1610)), NCHAR(1574), NCHAR(1610)), NCHAR(1740), NCHAR(1610)), NCHAR(1577), NCHAR(1607)), NCHAR(1572), NCHAR(1608)), NCHAR(1705), NCHAR(1603)), NCHAR(1600), N''), NCHAR(1648), N''), NCHAR(1611), N''), NCHAR(1612), N''), NCHAR(1613), N''), NCHAR(1614), N''), NCHAR(1615), N''), NCHAR(1616), N''), NCHAR(1617), N''), NCHAR(1618), N''), NCHAR(1619), N''), NCHAR(1620), N''), NCHAR(1621), N''), NCHAR(1622), N''), NCHAR(1623), N''), NCHAR(1624), N''), NCHAR(1625), N''), NCHAR(1626), N''), NCHAR(1627), N''), NCHAR(1628), N''), NCHAR(1629), N''), NCHAR(1630), N''), NCHAR(1631), N''), NCHAR(1632), N'0'), NCHAR(1776), N'0'), NCHAR(1633), N'1'), NCHAR(1777), N'1'), NCHAR(1634), N'2'), NCHAR(1778), N'2'), NCHAR(1635), N'3'), NCHAR(1779), N'3'), NCHAR(1636), N'4'), NCHAR(1780), N'4'), NCHAR(1637), N'5'), NCHAR(1781), N'5'), NCHAR(1638), N'6'), NCHAR(1782), N'6'), NCHAR(1639), N'7'), NCHAR(1783), N'7'), NCHAR(1640), N'8'), NCHAR(1784), N'8'), NCHAR(1641), N'9'), NCHAR(1785), N'9')) AS nvarchar(407)) COLLATE Latin1_General_100_BIN2",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_Name_Id",
                table: "Products",
                columns: new[] { "Name", "Id" })
                .Annotation("SqlServer:Include", new[] { "SearchName", "CategoryId", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_FullName_Email",
                table: "AspNetUsers",
                columns: new[] { "FullName", "Email" })
                .Annotation("SqlServer:Include", new[] { "SearchName" });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_SearchName",
                table: "AspNetUsers",
                column: "SearchName");

            // Product and Category search names now follow the full rule (also ة/ه, ؤ/و, ئ/ي and Arabic digits).
            migrationBuilder.Sql("UPDATE [Products] SET [SearchName] = LEFT(" + SearchNormalization.Sql("[Name]") + ", 250);");
            migrationBuilder.Sql("UPDATE [Categories] SET [SearchName] = LEFT(" + SearchNormalization.Sql("[Name]") + ", 200);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_Name_Id",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_FullName_Email",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_SearchName",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SearchName",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "SearchName",
                table: "Products",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250,
                oldCollation: "Latin1_General_100_BIN2");

            migrationBuilder.AlterColumn<string>(
                name: "SearchName",
                table: "Categories",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldCollation: "Latin1_General_100_BIN2");

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.CreateIndex(
                name: "IX_Products_Name_Id",
                table: "Products",
                columns: new[] { "Name", "Id" });
        }
    }
}
