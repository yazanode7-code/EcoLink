using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoLink.Migrations
{
    /// <inheritdoc />
    public partial class FixedBinPoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActualWeight",
                table: "PickupRequests");

            migrationBuilder.DropColumn(
                name: "DriverWeight",
                table: "PickupRequests");

            migrationBuilder.DropColumn(
                name: "PointsPerKgAtPickup",
                table: "PickupRequests");

            migrationBuilder.DropColumn(
                name: "PointsPerKg",
                table: "MaterialTypes");

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "PickupRequests",
                type: "decimal(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CapacityKg",
                table: "Bins",
                type: "decimal(10,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "PointsPerPickup",
                table: "Bins",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "PickupRequests");

            migrationBuilder.DropColumn(
                name: "CapacityKg",
                table: "Bins");

            migrationBuilder.DropColumn(
                name: "PointsPerPickup",
                table: "Bins");

            migrationBuilder.AddColumn<decimal>(
                name: "ActualWeight",
                table: "PickupRequests",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DriverWeight",
                table: "PickupRequests",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PointsPerKgAtPickup",
                table: "PickupRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PointsPerKg",
                table: "MaterialTypes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
