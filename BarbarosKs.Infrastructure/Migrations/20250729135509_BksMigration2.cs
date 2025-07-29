using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BksMigration2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentSlots_Items_ItemId",
                table: "EquipmentSlots");

            migrationBuilder.RenameColumn(
                name: "ItemId",
                table: "EquipmentSlots",
                newName: "ItemCode");

            migrationBuilder.RenameIndex(
                name: "IX_EquipmentSlots_ItemId",
                table: "EquipmentSlots",
                newName: "IX_EquipmentSlots_ItemCode");

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentSlots_Items_ItemCode",
                table: "EquipmentSlots",
                column: "ItemCode",
                principalTable: "Items",
                principalColumn: "Code",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentSlots_Items_ItemCode",
                table: "EquipmentSlots");

            migrationBuilder.RenameColumn(
                name: "ItemCode",
                table: "EquipmentSlots",
                newName: "ItemId");

            migrationBuilder.RenameIndex(
                name: "IX_EquipmentSlots_ItemCode",
                table: "EquipmentSlots",
                newName: "IX_EquipmentSlots_ItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentSlots_Items_ItemId",
                table: "EquipmentSlots",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Code",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
