using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CloudCapacity.OrderManagement.DAL.EF.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialOrderLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RequestHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RejectionCode = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Regions",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Regions", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "LedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Operation = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LedgerEntries_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderItem",
                columns: table => new
                {
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Region = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Cpu = table.Column<int>(type: "int", nullable: false),
                    RamMiB = table.Column<int>(type: "int", nullable: false),
                    StorageGiB = table.Column<int>(type: "int", nullable: false),
                    PublicIpCount = table.Column<int>(type: "int", nullable: false),
                    PublicIps = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItem", x => new { x.OrderId, x.Position });
                    table.ForeignKey(
                        name: "FK_OrderItem_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IpAddresses",
                columns: table => new
                {
                    Address = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpAddresses", x => x.Address);
                    table.ForeignKey(
                        name: "FK_IpAddresses_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IpAddresses_Regions_Region",
                        column: x => x.Region,
                        principalTable: "Regions",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LedgerAccounts",
                columns: table => new
                {
                    Owner = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Resource = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Balance = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerAccounts", x => new { x.Owner, x.Region, x.Resource, x.Purpose });
                    table.CheckConstraint("CK_LedgerAccount_Balance", " \"Balance\" >= 0 OR \"Purpose\" = 'Supply' ");
                    table.ForeignKey(
                        name: "FK_LedgerAccounts_Regions_Region",
                        column: x => x.Region,
                        principalTable: "Regions",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LedgerLine",
                columns: table => new
                {
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Owner = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Resource = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false),
                    BalanceAfter = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerLine", x => new { x.EntryId, x.Sequence });
                    table.ForeignKey(
                        name: "FK_LedgerLine_LedgerAccounts_Owner_Region_Resource_Purpose",
                        columns: x => new { x.Owner, x.Region, x.Resource, x.Purpose },
                        principalTable: "LedgerAccounts",
                        principalColumns: new[] { "Owner", "Region", "Resource", "Purpose" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LedgerLine_LedgerEntries_EntryId",
                        column: x => x.EntryId,
                        principalTable: "LedgerEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "LedgerEntries",
                columns: new[] { "Id", "CreatedAt", "Operation", "OrderId" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-4000-8000-000000000001"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Opening", null },
                    { new Guid("00000000-0000-4000-8000-000000000002"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Opening", null }
                });

            migrationBuilder.InsertData(
                table: "Regions",
                column: "Code",
                values: new object[]
                {
                    "tabriz",
                    "tehran"
                });

            migrationBuilder.InsertData(
                table: "IpAddresses",
                columns: new[] { "Address", "OrderId", "Region" },
                values: new object[,]
                {
                    { "192.0.2.10", null, "tehran" },
                    { "198.51.100.10", null, "tabriz" },
                    { "198.51.100.11", null, "tabriz" }
                });

            migrationBuilder.InsertData(
                table: "LedgerAccounts",
                columns: new[] { "Owner", "Purpose", "Region", "Resource", "Balance" },
                values: new object[,]
                {
                    { "$system", "Available", "tabriz", "Cpu", 32L },
                    { "$system", "Supply", "tabriz", "Cpu", -32L },
                    { "$system", "Available", "tabriz", "PublicIp", 2L },
                    { "$system", "Supply", "tabriz", "PublicIp", -2L },
                    { "$system", "Available", "tabriz", "RamMiB", 65536L },
                    { "$system", "Supply", "tabriz", "RamMiB", -65536L },
                    { "$system", "Available", "tabriz", "StorageGiB", 1024L },
                    { "$system", "Supply", "tabriz", "StorageGiB", -1024L },
                    { "$system", "Available", "tehran", "Cpu", 16L },
                    { "$system", "Supply", "tehran", "Cpu", -16L },
                    { "$system", "Available", "tehran", "PublicIp", 1L },
                    { "$system", "Supply", "tehran", "PublicIp", -1L },
                    { "$system", "Available", "tehran", "RamMiB", 32768L },
                    { "$system", "Supply", "tehran", "RamMiB", -32768L },
                    { "$system", "Available", "tehran", "StorageGiB", 512L },
                    { "$system", "Supply", "tehran", "StorageGiB", -512L }
                });

            migrationBuilder.InsertData(
                table: "LedgerLine",
                columns: new[] { "EntryId", "Sequence", "Amount", "BalanceAfter", "Owner", "Purpose", "Region", "Resource" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-4000-8000-000000000001"), 1, -16L, -16L, "$system", "Supply", "tehran", "Cpu" },
                    { new Guid("00000000-0000-4000-8000-000000000001"), 2, 16L, 16L, "$system", "Available", "tehran", "Cpu" },
                    { new Guid("00000000-0000-4000-8000-000000000001"), 3, -32768L, -32768L, "$system", "Supply", "tehran", "RamMiB" },
                    { new Guid("00000000-0000-4000-8000-000000000001"), 4, 32768L, 32768L, "$system", "Available", "tehran", "RamMiB" },
                    { new Guid("00000000-0000-4000-8000-000000000001"), 5, -512L, -512L, "$system", "Supply", "tehran", "StorageGiB" },
                    { new Guid("00000000-0000-4000-8000-000000000001"), 6, 512L, 512L, "$system", "Available", "tehran", "StorageGiB" },
                    { new Guid("00000000-0000-4000-8000-000000000001"), 7, -1L, -1L, "$system", "Supply", "tehran", "PublicIp" },
                    { new Guid("00000000-0000-4000-8000-000000000001"), 8, 1L, 1L, "$system", "Available", "tehran", "PublicIp" },
                    { new Guid("00000000-0000-4000-8000-000000000002"), 1, -32L, -32L, "$system", "Supply", "tabriz", "Cpu" },
                    { new Guid("00000000-0000-4000-8000-000000000002"), 2, 32L, 32L, "$system", "Available", "tabriz", "Cpu" },
                    { new Guid("00000000-0000-4000-8000-000000000002"), 3, -65536L, -65536L, "$system", "Supply", "tabriz", "RamMiB" },
                    { new Guid("00000000-0000-4000-8000-000000000002"), 4, 65536L, 65536L, "$system", "Available", "tabriz", "RamMiB" },
                    { new Guid("00000000-0000-4000-8000-000000000002"), 5, -1024L, -1024L, "$system", "Supply", "tabriz", "StorageGiB" },
                    { new Guid("00000000-0000-4000-8000-000000000002"), 6, 1024L, 1024L, "$system", "Available", "tabriz", "StorageGiB" },
                    { new Guid("00000000-0000-4000-8000-000000000002"), 7, -2L, -2L, "$system", "Supply", "tabriz", "PublicIp" },
                    { new Guid("00000000-0000-4000-8000-000000000002"), 8, 2L, 2L, "$system", "Available", "tabriz", "PublicIp" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_IpAddresses_OrderId",
                table: "IpAddresses",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_IpAddresses_Region_OrderId",
                table: "IpAddresses",
                columns: new[] { "Region", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerAccounts_Region",
                table: "LedgerAccounts",
                column: "Region");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_OrderId_Operation",
                table: "LedgerEntries",
                columns: new[] { "OrderId", "Operation" },
                unique: true,
                filter: "[OrderId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerLine_Owner_Region_Resource_Purpose",
                table: "LedgerLine",
                columns: new[] { "Owner", "Region", "Resource", "Purpose" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CustomerId_CreatedAt_Id",
                table: "Orders",
                columns: new[] { "CustomerId", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CustomerId_IdempotencyKey",
                table: "Orders",
                columns: new[] { "CustomerId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_ExpiresAt",
                table: "Orders",
                columns: new[] { "Status", "ExpiresAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IpAddresses");

            migrationBuilder.DropTable(
                name: "LedgerLine");

            migrationBuilder.DropTable(
                name: "OrderItem");

            migrationBuilder.DropTable(
                name: "LedgerAccounts");

            migrationBuilder.DropTable(
                name: "LedgerEntries");

            migrationBuilder.DropTable(
                name: "Regions");

            migrationBuilder.DropTable(
                name: "Orders");
        }
    }
}
