using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CloudCapacity.OrderManagement.DAL.EF.Data.Migrations
{
    /// <inheritdoc />
    public partial class SingleRegionOrderRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "Orders",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Orders",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                table: "OrderItem",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "LedgerAccounts",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "IpAddresses",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.Sql("""
                WITH [SingleRegionOrders] AS (
                    SELECT [OrderId], MIN([Region]) AS [Region]
                    FROM [OrderItem]
                    GROUP BY [OrderId]
                    HAVING MIN([Region]) = MAX([Region])
                )
                UPDATE o
                SET [Region] = r.[Region]
                FROM [Orders] o
                JOIN [SingleRegionOrders] r ON r.[OrderId] = o.[Id];

                UPDATE i
                SET [Region] = NULL
                FROM [OrderItem] i
                JOIN [Orders] o ON o.[Id] = i.[OrderId]
                WHERE o.[Region] IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE i
                SET [Region] = o.[Region]
                FROM [OrderItem] i
                JOIN [Orders] o ON o.[Id] = i.[OrderId]
                WHERE i.[Region] IS NULL AND o.[Region] IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "Region",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "LedgerAccounts");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "IpAddresses");

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                table: "OrderItem",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32,
                oldNullable: true);
        }
    }
}
