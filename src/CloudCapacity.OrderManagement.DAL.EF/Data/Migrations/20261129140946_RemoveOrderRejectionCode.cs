using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CloudCapacity.OrderManagement.DAL.EF.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveOrderRejectionCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RejectionCode",
                table: "Orders");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RejectionCode",
                table: "Orders",
                type: "nvarchar(48)",
                maxLength: 48,
                nullable: true);
        }
    }
}
