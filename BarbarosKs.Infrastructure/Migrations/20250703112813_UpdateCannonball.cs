using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCannonball : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActiveCannonballType",
                table: "Ships");

            migrationBuilder.AddColumn<int>(
                name: "ActiveCannonballTypeId",
                table: "Ships",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CannonballTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PrefabPath = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ProjectilePrefabPath = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IconPath = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BaseDamage = table.Column<int>(type: "integer", nullable: false),
                    RangeBonus = table.Column<float>(type: "real", nullable: false),
                    AccuracyBonus = table.Column<float>(type: "real", nullable: false),
                    CriticalChanceBonus = table.Column<float>(type: "real", nullable: false),
                    SpeedMultiplier = table.Column<float>(type: "real", nullable: false),
                    PurchasePrice = table.Column<int>(type: "integer", nullable: false),
                    SellPrice = table.Column<int>(type: "integer", nullable: false),
                    RequiredLevel = table.Column<int>(type: "integer", nullable: false),
                    Rarity = table.Column<int>(type: "integer", nullable: false),
                    MaxStackSize = table.Column<int>(type: "integer", nullable: false),
                    Weight = table.Column<int>(type: "integer", nullable: false),
                    SpecialEffectsJson = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CannonballTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShipCannonballInventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ShipId = table.Column<Guid>(type: "uuid", nullable: false),
                    CannonballTypeId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShipCannonballInventory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShipCannonballInventory_CannonballTypes_CannonballTypeId",
                        column: x => x.CannonballTypeId,
                        principalTable: "CannonballTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShipCannonballInventory_Ships_ShipId",
                        column: x => x.ShipId,
                        principalTable: "Ships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CannonballTypes_Code",
                table: "CannonballTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CannonballTypes_Name",
                table: "CannonballTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShipCannonballInventory_CannonballTypeId",
                table: "ShipCannonballInventory",
                column: "CannonballTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ShipCannonballInventory_ShipId_CannonballTypeId",
                table: "ShipCannonballInventory",
                columns: new[] { "ShipId", "CannonballTypeId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShipCannonballInventory");

            migrationBuilder.DropTable(
                name: "CannonballTypes");

            migrationBuilder.DropColumn(
                name: "ActiveCannonballTypeId",
                table: "Ships");

            migrationBuilder.AddColumn<string>(
                name: "ActiveCannonballType",
                table: "Ships",
                type: "text",
                nullable: true);
        }
    }
}
