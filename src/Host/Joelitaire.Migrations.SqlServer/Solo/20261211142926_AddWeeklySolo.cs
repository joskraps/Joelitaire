using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Solo.Migrations
{
    /// <inheritdoc />
    public partial class AddWeeklySolo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "WeeklyStart",
                table: "SoloGames",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_OwnerId",
                table: "SoloGames",
                column: "OwnerId",
                unique: true,
                filter: "[WeeklyStart] IS NOT NULL AND [Outcome] = 'inProgress'");

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_OwnerId_WeeklyStart",
                table: "SoloGames",
                columns: new[] { "OwnerId", "WeeklyStart" });

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_WeeklyStart_Outcome_OwnerId",
                table: "SoloGames",
                columns: new[] { "WeeklyStart", "Outcome", "OwnerId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SoloGames_OwnerId",
                table: "SoloGames");

            migrationBuilder.DropIndex(
                name: "IX_SoloGames_OwnerId_WeeklyStart",
                table: "SoloGames");

            migrationBuilder.DropIndex(
                name: "IX_SoloGames_WeeklyStart_Outcome_OwnerId",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "WeeklyStart",
                table: "SoloGames");
        }
    }
}
