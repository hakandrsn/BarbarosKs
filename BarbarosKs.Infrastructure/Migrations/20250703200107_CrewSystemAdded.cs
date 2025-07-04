using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BarbarosKs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CrewSystemAdded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrewTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    Tier = table.Column<int>(type: "integer", nullable: false),
                    Rarity = table.Column<int>(type: "integer", nullable: false),
                    HireCost = table.Column<int>(type: "integer", nullable: false),
                    MonthlySalary = table.Column<int>(type: "integer", nullable: false),
                    RequiredLevel = table.Column<int>(type: "integer", nullable: false),
                    MaxSlots = table.Column<int>(type: "integer", nullable: false),
                    InventoryStackSize = table.Column<int>(type: "integer", nullable: false),
                    PropertiesJson = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrewTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShipCrewInventories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ShipId = table.Column<Guid>(type: "uuid", nullable: false),
                    CrewTypeId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShipCrewInventories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShipCrewInventories_CrewTypes_CrewTypeId",
                        column: x => x.CrewTypeId,
                        principalTable: "CrewTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShipCrewInventories_Ships_ShipId",
                        column: x => x.ShipId,
                        principalTable: "Ships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrewTypes_Code",
                table: "CrewTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrewTypes_Name",
                table: "CrewTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrewTypes_Role_Tier",
                table: "CrewTypes",
                columns: new[] { "Role", "Tier" });

            migrationBuilder.CreateIndex(
                name: "IX_ShipCrewInventories_CrewTypeId",
                table: "ShipCrewInventories",
                column: "CrewTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ShipCrewInventories_ShipId_CrewTypeId",
                table: "ShipCrewInventories",
                columns: new[] { "ShipId", "CrewTypeId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShipCrewInventories");

            migrationBuilder.DropTable(
                name: "CrewTypes");
        }
    }
}
