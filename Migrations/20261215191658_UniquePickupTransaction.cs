using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoLink.Migrations
{
    /// <inheritdoc />
    public partial class UniquePickupTransaction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_PickupRequestId",
                table: "WalletTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_PickupRequestId",
                table: "WalletTransactions",
                column: "PickupRequestId",
                unique: true,
                filter: "[PickupRequestId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_PickupRequestId",
                table: "WalletTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_PickupRequestId",
                table: "WalletTransactions",
                column: "PickupRequestId");
        }
    }
}
