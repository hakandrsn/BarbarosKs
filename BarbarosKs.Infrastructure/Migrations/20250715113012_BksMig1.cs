using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BksMig1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_ShipCannonballInventory",
                table: "ShipCannonballInventory");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "ShipCannonballInventory");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ShipCannonballInventory",
                table: "ShipCannonballInventory",
                columns: new[] { "ShipId", "CannonballCode" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_ShipCannonballInventory",
                table: "ShipCannonballInventory");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "ShipCannonballInventory",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddPrimaryKey(
                name: "PK_ShipCannonballInventory",
                table: "ShipCannonballInventory",
                column: "Id");
        }
    }
}
