using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CannonballsFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShipCannonballInventory_CannonballTypes_CannonballTypeId",
                table: "ShipCannonballInventory");

            migrationBuilder.DropColumn(
                name: "AccuracyBonus",
                table: "CannonballTypes");

            migrationBuilder.DropColumn(
                name: "IconPath",
                table: "CannonballTypes");

            migrationBuilder.DropColumn(
                name: "PrefabPath",
                table: "CannonballTypes");

            migrationBuilder.RenameColumn(
                name: "ActiveCannonballTypeId",
                table: "Ships",
                newName: "ActiveCannonballCode");

            migrationBuilder.RenameColumn(
                name: "CannonballTypeId",
                table: "ShipCannonballInventory",
                newName: "CannonballCode");

            migrationBuilder.RenameIndex(
                name: "IX_ShipCannonballInventory_ShipId_CannonballTypeId",
                table: "ShipCannonballInventory",
                newName: "IX_ShipCannonballInventory_ShipId_CannonballCode");

            migrationBuilder.RenameIndex(
                name: "IX_ShipCannonballInventory_CannonballTypeId",
                table: "ShipCannonballInventory",
                newName: "IX_ShipCannonballInventory_CannonballCode");

            migrationBuilder.RenameColumn(
                name: "ProjectilePrefabPath",
                table: "CannonballTypes",
                newName: "IconName");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_CannonballTypes_Code",
                table: "CannonballTypes",
                column: "Code");

            migrationBuilder.AddForeignKey(
                name: "FK_ShipCannonballInventory_CannonballTypes_CannonballCode",
                table: "ShipCannonballInventory",
                column: "CannonballCode",
                principalTable: "CannonballTypes",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShipCannonballInventory_CannonballTypes_CannonballCode",
                table: "ShipCannonballInventory");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CannonballTypes_Code",
                table: "CannonballTypes");

            migrationBuilder.RenameColumn(
                name: "ActiveCannonballCode",
                table: "Ships",
                newName: "ActiveCannonballTypeId");

            migrationBuilder.RenameColumn(
                name: "CannonballCode",
                table: "ShipCannonballInventory",
                newName: "CannonballTypeId");

            migrationBuilder.RenameIndex(
                name: "IX_ShipCannonballInventory_ShipId_CannonballCode",
                table: "ShipCannonballInventory",
                newName: "IX_ShipCannonballInventory_ShipId_CannonballTypeId");

            migrationBuilder.RenameIndex(
                name: "IX_ShipCannonballInventory_CannonballCode",
                table: "ShipCannonballInventory",
                newName: "IX_ShipCannonballInventory_CannonballTypeId");

            migrationBuilder.RenameColumn(
                name: "IconName",
                table: "CannonballTypes",
                newName: "ProjectilePrefabPath");

            migrationBuilder.AddColumn<float>(
                name: "AccuracyBonus",
                table: "CannonballTypes",
                type: "real",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.AddColumn<string>(
                name: "IconPath",
                table: "CannonballTypes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PrefabPath",
                table: "CannonballTypes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddForeignKey(
                name: "FK_ShipCannonballInventory_CannonballTypes_CannonballTypeId",
                table: "ShipCannonballInventory",
                column: "CannonballTypeId",
                principalTable: "CannonballTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
