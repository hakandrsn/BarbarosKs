using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BksMig4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SpeedMultiplier",
                table: "Cannonballs",
                newName: "CriticalHitMultiplierBonus");

            migrationBuilder.AddColumn<float>(
                name: "AccuracyBonus",
                table: "Cannonballs",
                type: "real",
                nullable: false,
                defaultValue: 0f);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccuracyBonus",
                table: "Cannonballs");

            migrationBuilder.RenameColumn(
                name: "CriticalHitMultiplierBonus",
                table: "Cannonballs",
                newName: "SpeedMultiplier");
        }
    }
}
