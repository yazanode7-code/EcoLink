using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoLink.Migrations
{
    /// <inheritdoc />
    public partial class MaterialTypeFactory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FactoryId",
                table: "MaterialTypes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaterialTypes_FactoryId",
                table: "MaterialTypes",
                column: "FactoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_MaterialTypes_Factories_FactoryId",
                table: "MaterialTypes",
                column: "FactoryId",
                principalTable: "Factories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MaterialTypes_Factories_FactoryId",
                table: "MaterialTypes");

            migrationBuilder.DropIndex(
                name: "IX_MaterialTypes_FactoryId",
                table: "MaterialTypes");

            migrationBuilder.DropColumn(
                name: "FactoryId",
                table: "MaterialTypes");
        }
    }
}
