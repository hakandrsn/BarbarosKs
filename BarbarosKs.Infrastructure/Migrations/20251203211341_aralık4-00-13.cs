using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class aralık40013 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShipItems_ShipId",
                table: "ShipItems");

            migrationBuilder.CreateIndex(
                name: "IX_ShipItems_ShipId_Location_SlotIndex",
                table: "ShipItems",
                columns: new[] { "ShipId", "Location", "SlotIndex" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShipItems_ShipId_Location_SlotIndex",
                table: "ShipItems");

            migrationBuilder.CreateIndex(
                name: "IX_ShipItems_ShipId",
                table: "ShipItems",
                column: "ShipId");
        }
    }
}
