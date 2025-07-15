using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CBFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShipCannonballInventory_CannonballTypes_CannonballCode",
                table: "ShipCannonballInventory");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CannonballTypes_Code",
                table: "CannonballTypes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CannonballTypes",
                table: "CannonballTypes");

            migrationBuilder.RenameTable(
                name: "CannonballTypes",
                newName: "Cannonballs");

            migrationBuilder.RenameIndex(
                name: "IX_CannonballTypes_Name",
                table: "Cannonballs",
                newName: "IX_Cannonballs_Name");

            migrationBuilder.RenameIndex(
                name: "IX_CannonballTypes_Code",
                table: "Cannonballs",
                newName: "IX_Cannonballs_Code");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Cannonballs_Code",
                table: "Cannonballs",
                column: "Code");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Cannonballs",
                table: "Cannonballs",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ShipCannonballInventory_Cannonballs_CannonballCode",
                table: "ShipCannonballInventory",
                column: "CannonballCode",
                principalTable: "Cannonballs",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShipCannonballInventory_Cannonballs_CannonballCode",
                table: "ShipCannonballInventory");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Cannonballs_Code",
                table: "Cannonballs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Cannonballs",
                table: "Cannonballs");

            migrationBuilder.RenameTable(
                name: "Cannonballs",
                newName: "CannonballTypes");

            migrationBuilder.RenameIndex(
                name: "IX_Cannonballs_Name",
                table: "CannonballTypes",
                newName: "IX_CannonballTypes_Name");

            migrationBuilder.RenameIndex(
                name: "IX_Cannonballs_Code",
                table: "CannonballTypes",
                newName: "IX_CannonballTypes_Code");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_CannonballTypes_Code",
                table: "CannonballTypes",
                column: "Code");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CannonballTypes",
                table: "CannonballTypes",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ShipCannonballInventory_CannonballTypes_CannonballCode",
                table: "ShipCannonballInventory",
                column: "CannonballCode",
                principalTable: "CannonballTypes",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
