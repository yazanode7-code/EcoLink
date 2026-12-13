using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoLink.Migrations
{
    /// <inheritdoc />
    public partial class PointsPerMaterial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PointsPerPickup",
                table: "MaterialTypes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PointsPerPickup",
                table: "MaterialTypes");
        }
    }
}
