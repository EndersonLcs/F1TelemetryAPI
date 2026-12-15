using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace F1Telemetry.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPhase3OpenF1AndRaceControl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NameAcronym",
                table: "Drivers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TeamColor",
                table: "Drivers",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RaceControlEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionKey = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LapNumber = table.Column<int>(type: "integer", nullable: true),
                    Category = table.Column<string>(type: "text", nullable: false),
                    Flag = table.Column<string>(type: "text", nullable: true),
                    Scope = table.Column<string>(type: "text", nullable: true),
                    DriverNumber = table.Column<int>(type: "integer", nullable: true),
                    Message = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RaceControlEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RaceControlEvents_Sessions_SessionKey",
                        column: x => x.SessionKey,
                        principalTable: "Sessions",
                        principalColumn: "SessionKey",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RaceControlEvents_SessionKey_Date",
                table: "RaceControlEvents",
                columns: new[] { "SessionKey", "Date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RaceControlEvents");

            migrationBuilder.DropColumn(
                name: "NameAcronym",
                table: "Drivers");

            migrationBuilder.DropColumn(
                name: "TeamColor",
                table: "Drivers");
        }
    }
}
