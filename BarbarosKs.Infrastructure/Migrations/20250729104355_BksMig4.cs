using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BksMig4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentSlots_Items_ItemId",
                table: "EquipmentSlots");

            migrationBuilder.DropForeignKey(
                name: "FK_InventoryItems_Items_ItemId",
                table: "InventoryItems");

            migrationBuilder.DropForeignKey(
                name: "FK_RecipeIngredients_Items_ItemId",
                table: "RecipeIngredients");

            migrationBuilder.DropForeignKey(
                name: "FK_Recipes_Items_ResultItemId",
                table: "Recipes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Items",
                table: "Items");

            migrationBuilder.DropIndex(
                name: "IX_Items_Code",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "Items");

            migrationBuilder.RenameColumn(
                name: "ItemId",
                table: "InventoryItems",
                newName: "ItemCode");

            migrationBuilder.RenameIndex(
                name: "IX_InventoryItems_ItemId",
                table: "InventoryItems",
                newName: "IX_InventoryItems_ItemCode");

            migrationBuilder.AlterColumn<int>(
                name: "Code",
                table: "Items",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Items",
                table: "Items",
                column: "Code");

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentSlots_Items_ItemId",
                table: "EquipmentSlots",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Code",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryItems_Items_ItemCode",
                table: "InventoryItems",
                column: "ItemCode",
                principalTable: "Items",
                principalColumn: "Code",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeIngredients_Items_ItemId",
                table: "RecipeIngredients",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Code",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Recipes_Items_ResultItemId",
                table: "Recipes",
                column: "ResultItemId",
                principalTable: "Items",
                principalColumn: "Code",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentSlots_Items_ItemId",
                table: "EquipmentSlots");

            migrationBuilder.DropForeignKey(
                name: "FK_InventoryItems_Items_ItemCode",
                table: "InventoryItems");

            migrationBuilder.DropForeignKey(
                name: "FK_RecipeIngredients_Items_ItemId",
                table: "RecipeIngredients");

            migrationBuilder.DropForeignKey(
                name: "FK_Recipes_Items_ResultItemId",
                table: "Recipes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Items",
                table: "Items");

            migrationBuilder.RenameColumn(
                name: "ItemCode",
                table: "InventoryItems",
                newName: "ItemId");

            migrationBuilder.RenameIndex(
                name: "IX_InventoryItems_ItemCode",
                table: "InventoryItems",
                newName: "IX_InventoryItems_ItemId");

            migrationBuilder.AlterColumn<int>(
                name: "Code",
                table: "Items",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer")
                .OldAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "Items",
                type: "integer",
                nullable: false,
                defaultValue: 0)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Items",
                table: "Items",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Items_Code",
                table: "Items",
                column: "Code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentSlots_Items_ItemId",
                table: "EquipmentSlots",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryItems_Items_ItemId",
                table: "InventoryItems",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeIngredients_Items_ItemId",
                table: "RecipeIngredients",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Recipes_Items_ResultItemId",
                table: "Recipes",
                column: "ResultItemId",
                principalTable: "Items",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
