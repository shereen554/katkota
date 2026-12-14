using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ListIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Shipments_CompanyId",
                table: "Shipments");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_UserId",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_CompanyId_CreatedAt_Reference",
                table: "Shipments",
                columns: new[] { "CompanyId", "CreatedAt", "Reference" },
                descending: new[] { false, true, false });

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_CreatedAt_Reference",
                table: "Shipments",
                columns: new[] { "CreatedAt", "Reference" },
                descending: new[] { true, false });

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_Open_DueAt",
                table: "Shipments",
                columns: new[] { "DueAt", "Reference" },
                filter: "[Status] IN (1, 2, 3) AND [IsDeleted] = 0")
                .Annotation("SqlServer:Include", new[] { "OrderId", "CompanyId" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Name_Id",
                table: "Products",
                columns: new[] { "Name", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CreatedAt_Id",
                table: "Orders",
                columns: new[] { "CreatedAt", "Id" },
                descending: new bool[0])
                .Annotation("SqlServer:Include", new[] { "OrderNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_CreatedAt_Id",
                table: "Orders",
                columns: new[] { "Status", "CreatedAt", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId_CreatedAt_Id",
                table: "Orders",
                columns: new[] { "UserId", "CreatedAt", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_CreatedAt",
                table: "Notifications",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Shipments_CompanyId_CreatedAt_Reference",
                table: "Shipments");

            migrationBuilder.DropIndex(
                name: "IX_Shipments_CreatedAt_Reference",
                table: "Shipments");

            migrationBuilder.DropIndex(
                name: "IX_Shipments_Open_DueAt",
                table: "Shipments");

            migrationBuilder.DropIndex(
                name: "IX_Products_Name_Id",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Orders_CreatedAt_Id",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status_CreatedAt_Id",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_UserId_CreatedAt_Id",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_CreatedAt",
                table: "Notifications");

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_CompanyId",
                table: "Shipments",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status",
                table: "Orders",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_UserId",
                table: "Orders",
                column: "UserId");
        }
    }
}
