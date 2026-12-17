using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Solo.Migrations
{
    /// <inheritdoc />
    public partial class AddSoloChallenges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ChallengeDay",
                table: "SoloGames",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ChallengeKind",
                table: "SoloGames",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SoloChallengeDeals",
                columns: table => new
                {
                    Day = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Board = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoloChallengeDeals", x => x.Day);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_OwnerId_ChallengeDay",
                table: "SoloGames",
                columns: new[] { "OwnerId", "ChallengeDay" },
                unique: true,
                filter: "[ChallengeDay] IS NOT NULL AND [Outcome] = 'inProgress'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SoloChallengeDeals");

            migrationBuilder.DropIndex(
                name: "IX_SoloGames_OwnerId_ChallengeDay",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "ChallengeDay",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "ChallengeKind",
                table: "SoloGames");
        }
    }
}
