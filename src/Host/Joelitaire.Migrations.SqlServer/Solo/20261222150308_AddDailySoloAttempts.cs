using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Solo.Migrations
{
    /// <inheritdoc />
    public partial class AddDailySoloAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DailyAttempt",
                table: "SoloGames",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DailyPracticeDay",
                table: "SoloGames",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.Sql("EXEC(N'UPDATE [SoloGames] SET [DailyAttempt] = 1 WHERE [IsDaily] = 1 AND [RankedPeriodStart] IS NOT NULL');");

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_OwnerId_DailyPracticeDay",
                table: "SoloGames",
                columns: new[] { "OwnerId", "DailyPracticeDay" },
                unique: true,
                filter: "[DailyPracticeDay] IS NOT NULL AND [Outcome] = 'inProgress'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SoloGames_OwnerId_DailyPracticeDay",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "DailyAttempt",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "DailyPracticeDay",
                table: "SoloGames");
        }
    }
}
