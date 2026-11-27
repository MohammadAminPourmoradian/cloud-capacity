using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CloudCapacity.OrderManagement.DAL.EF.Data.Migrations
{
    /// <inheritdoc />
    public partial class GlobalCustomerLedgerAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LedgerAccounts_Regions_Region",
                table: "LedgerAccounts");

            migrationBuilder.DropIndex(
                name: "IX_LedgerAccounts_Region",
                table: "LedgerAccounts");

            migrationBuilder.DropForeignKey(
                name: "FK_LedgerLine_LedgerAccounts_Owner_Region_Resource_Purpose",
                table: "LedgerLine");

            migrationBuilder.Sql("""
                INSERT INTO [LedgerAccounts] ([Owner], [Region], [Resource], [Purpose], [Balance])
                SELECT [Owner], N'', [Resource], [Purpose], SUM([Balance])
                FROM [LedgerAccounts]
                WHERE [Owner] <> N'$system'
                GROUP BY [Owner], [Resource], [Purpose];

                WITH [RunningBalances] AS (
                    SELECT l.[EntryId], l.[Sequence],
                        SUM(l.[Amount]) OVER (
                            PARTITION BY l.[Owner], l.[Resource], l.[Purpose]
                            ORDER BY e.[CreatedAt], l.[EntryId], l.[Sequence]
                            ROWS UNBOUNDED PRECEDING
                        ) AS [GlobalBalance]
                    FROM [LedgerLine] l
                    JOIN [LedgerEntries] e ON e.[Id] = l.[EntryId]
                    WHERE l.[Owner] <> N'$system'
                )
                UPDATE l
                SET [Region] = N'', [BalanceAfter] = r.[GlobalBalance]
                FROM [LedgerLine] l
                JOIN [RunningBalances] r ON r.[EntryId] = l.[EntryId] AND r.[Sequence] = l.[Sequence];

                DELETE FROM [LedgerAccounts] WHERE [Owner] <> N'$system' AND [Region] <> N'';
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerLine_LedgerAccounts_Owner_Region_Resource_Purpose",
                table: "LedgerLine",
                columns: new[] { "Owner", "Region", "Resource", "Purpose" },
                principalTable: "LedgerAccounts",
                principalColumns: new[] { "Owner", "Region", "Resource", "Purpose" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddCheckConstraint(
                name: "CK_LedgerAccount_Region",
                table: "LedgerAccounts",
                sql: "([Owner] = N'$system' AND [Region] <> N'') OR ([Owner] <> N'$system' AND [Region] = N'')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [LedgerAccounts] WHERE [Owner] <> N'$system')
                    THROW 51001, 'Restore a pre-migration backup to recover regional customer accounts.', 1;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "CK_LedgerAccount_Region",
                table: "LedgerAccounts");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerAccounts_Region",
                table: "LedgerAccounts",
                column: "Region");

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerAccounts_Regions_Region",
                table: "LedgerAccounts",
                column: "Region",
                principalTable: "Regions",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
