using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SheinRequestsAndBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SheinCountries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SheinCountries", x => x.Id);
                    table.CheckConstraint("CK_SheinCountries_ExchangeRate", "[ExchangeRate] > 0");
                });

            migrationBuilder.CreateTable(
                name: "SheinBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CountryId = table.Column<int>(type: "int", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    OrderedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SheinOrderNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TotalPaidToShein = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    TotalShipping = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ArrivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SheinBatches", x => x.Id);
                    table.CheckConstraint("CK_SheinBatches_Costs", "([TotalPaidToShein] IS NULL OR [TotalPaidToShein] >= 0) AND ([TotalShipping] IS NULL OR [TotalShipping] >= 0)");
                    table.CheckConstraint("CK_SheinBatches_ExchangeRate", "[ExchangeRate] > 0");
                    table.ForeignKey(
                        name: "FK_SheinBatches_SheinCountries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "SheinCountries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SheinRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CountryId = table.Column<int>(type: "int", nullable: false),
                    ProductUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Size = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Color = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ContactName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContactPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SheinUnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    LocalShippingFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    DepositRequired = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    QuoteExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    QuotedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    QuoteExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveryFullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DeliveryPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    DeliveryCountry = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DeliveryCity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DeliveryArea = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DeliveryStreet = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    DeliveryBuilding = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DeliveryFloor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DeliveryApartment = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RejectedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DepositPaid = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    DepositPaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DepositPaymentMethod = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DepositNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BatchId = table.Column<int>(type: "int", nullable: true),
                    ArrivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailureReason = table.Column<int>(type: "int", nullable: true),
                    FailureNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FailedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RefundStatus = table.Column<int>(type: "int", nullable: true),
                    RefundedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RefundNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SheinRequests", x => x.Id);
                    table.CheckConstraint("CK_SheinRequests_Prices", "([SheinUnitPrice] IS NULL OR [SheinUnitPrice] > 0) AND ([UnitPrice] IS NULL OR [UnitPrice] > 0) AND ([LocalShippingFee] IS NULL OR [LocalShippingFee] >= 0) AND ([DepositRequired] IS NULL OR [DepositRequired] > 0) AND ([DepositPaid] IS NULL OR [DepositPaid] > 0)");
                    table.CheckConstraint("CK_SheinRequests_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_SheinRequests_AspNetUsers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SheinRequests_SheinBatches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "SheinBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SheinRequests_SheinCountries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "SheinCountries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SheinRequestImages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SheinRequestImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SheinRequestImages_SheinRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "SheinRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SheinBatches_CountryId",
                table: "SheinBatches",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_SheinBatches_OrderedAt",
                table: "SheinBatches",
                column: "OrderedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SheinCountries_Name",
                table: "SheinCountries",
                column: "Name",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_SheinRequestImages_RequestId_SortOrder",
                table: "SheinRequestImages",
                columns: new[] { "RequestId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_SheinRequests_BatchId",
                table: "SheinRequests",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_SheinRequests_CountryId",
                table: "SheinRequests",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_SheinRequests_CustomerId_CreatedAt",
                table: "SheinRequests",
                columns: new[] { "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SheinRequests_Status_CreatedAt",
                table: "SheinRequests",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SheinRequestImages");

            migrationBuilder.DropTable(
                name: "SheinRequests");

            migrationBuilder.DropTable(
                name: "SheinBatches");

            migrationBuilder.DropTable(
                name: "SheinCountries");
        }
    }
}
