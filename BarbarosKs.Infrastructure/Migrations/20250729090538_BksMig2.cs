using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BksMig2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttackRate",
                table: "Ships");

            migrationBuilder.DropColumn(
                name: "CannonPower",
                table: "Ships");

            migrationBuilder.DropColumn(
                name: "CriticalHitDamage",
                table: "Ships");

            migrationBuilder.RenameColumn(
                name: "HealingCannonPower",
                table: "Ships",
                newName: "CriticalHitMultiplier");

            migrationBuilder.AlterColumn<float>(
                name: "MaxHoldWeight",
                table: "Ships",
                type: "real",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<int>(
                name: "InventoryLength",
                table: "Ships",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TotalDamageDealt",
                table: "Ships",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TotalDamageTaken",
                table: "Ships",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InventoryLength",
                table: "Ships");

            migrationBuilder.DropColumn(
                name: "TotalDamageDealt",
                table: "Ships");

            migrationBuilder.DropColumn(
                name: "TotalDamageTaken",
                table: "Ships");

            migrationBuilder.RenameColumn(
                name: "CriticalHitMultiplier",
                table: "Ships",
                newName: "HealingCannonPower");

            migrationBuilder.AlterColumn<int>(
                name: "MaxHoldWeight",
                table: "Ships",
                type: "integer",
                nullable: false,
                oldClrType: typeof(float),
                oldType: "real");

            migrationBuilder.AddColumn<float>(
                name: "AttackRate",
                table: "Ships",
                type: "real",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.AddColumn<float>(
                name: "CannonPower",
                table: "Ships",
                type: "real",
                nullable: false,
                defaultValue: 0f);

            migrationBuilder.AddColumn<float>(
                name: "CriticalHitDamage",
                table: "Ships",
                type: "real",
                nullable: false,
                defaultValue: 0f);
        }
    }
}
