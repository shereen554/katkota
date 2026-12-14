using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConcurrencyCountersRateLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Shipments",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "SheinRequests",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Orders",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "OrderItems",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AdminUnreadCount",
                table: "Conversations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CustomerUnreadCount",
                table: "Conversations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "RateLimitSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    LoginMaxFailures = table.Column<int>(type: "int", nullable: false),
                    LoginWindowMinutes = table.Column<int>(type: "int", nullable: false),
                    LoginBlockMinutes = table.Column<int>(type: "int", nullable: false),
                    RegisterPerHour = table.Column<int>(type: "int", nullable: false),
                    ChatMessagesPerMinute = table.Column<int>(type: "int", nullable: false),
                    RefreshPerMinute = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RateLimitSettings", x => x.Id);
                    table.CheckConstraint("CK_RateLimitSettings_Positive", "[LoginMaxFailures] > 0 AND [LoginWindowMinutes] > 0 AND [LoginBlockMinutes] > 0 AND [RegisterPerHour] > 0 AND [ChatMessagesPerMinute] > 0 AND [RefreshPerMinute] > 0");
                    table.CheckConstraint("CK_RateLimitSettings_Singleton", "[Id] = 1");
                });

            migrationBuilder.InsertData(
                table: "RateLimitSettings",
                columns: new[] { "Id", "ChatMessagesPerMinute", "LoginBlockMinutes", "LoginMaxFailures", "LoginWindowMinutes", "RefreshPerMinute", "RegisterPerHour", "UpdatedAt" },
                values: new object[] { 1, 20, 15, 5, 15, 30, 5, null });

            // Fill the new unread counters from the messages already stored.
            migrationBuilder.Sql(@"
UPDATE c SET
  AdminUnreadCount = (SELECT COUNT(*) FROM ChatMessages m WHERE m.ConversationId = c.Id AND m.Sender = 1
                      AND (c.AdminLastReadAt IS NULL OR m.CreatedAt > c.AdminLastReadAt)),
  CustomerUnreadCount = (SELECT COUNT(*) FROM ChatMessages m WHERE m.ConversationId = c.Id AND m.Sender <> 1
                      AND (c.CustomerLastReadAt IS NULL OR m.CreatedAt > c.CustomerLastReadAt))
FROM Conversations c;");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_AdminUnreadCount",
                table: "Conversations",
                column: "AdminUnreadCount",
                filter: "[AdminUnreadCount] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_CustomerId_CustomerUnreadCount",
                table: "Conversations",
                columns: new[] { "CustomerId", "CustomerUnreadCount" },
                filter: "[CustomerUnreadCount] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_LastMessageAt_Id",
                table: "Conversations",
                columns: new[] { "LastMessageAt", "Id" },
                descending: new[] { true, false },
                filter: "[LastMessageAt] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RateLimitSettings");

            migrationBuilder.DropIndex(
                name: "IX_Conversations_AdminUnreadCount",
                table: "Conversations");

            migrationBuilder.DropIndex(
                name: "IX_Conversations_CustomerId_CustomerUnreadCount",
                table: "Conversations");

            migrationBuilder.DropIndex(
                name: "IX_Conversations_LastMessageAt_Id",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "SheinRequests");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "AdminUnreadCount",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "CustomerUnreadCount",
                table: "Conversations");
        }
    }
}
