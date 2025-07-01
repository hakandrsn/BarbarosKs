using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAttackRateToShip : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<float>(
                name: "AttackRate",
                table: "Ships",
                type: "real",
                nullable: false,
                defaultValue: 0f);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttackRate",
                table: "Ships");
        }
    }
}
