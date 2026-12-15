using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoLink.Migrations
{
    /// <inheritdoc />
    public partial class RewardOrderRejectReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RejectReason",
                table: "RewardOrders",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RejectReason",
                table: "RewardOrders");
        }
    }
}
