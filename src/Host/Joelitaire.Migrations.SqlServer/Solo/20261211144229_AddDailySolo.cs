using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Solo.Migrations
{
    /// <inheritdoc />
    public partial class AddDailySolo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.RenameColumn(
                name: "WeeklyStart",
                table: "SoloGames",
                newName: "RankedPeriodStart");

            migrationBuilder.AddColumn<bool>(
                name: "IsDaily",
                table: "SoloGames",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "SoloDailyDeals",
                columns: table => new
                {
                    Day = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Board = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoloDailyDeals", x => x.Day);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_OwnerId",
                table: "SoloGames",
                column: "OwnerId",
                unique: true,
                filter: "[RankedPeriodStart] IS NOT NULL AND [Outcome] = 'inProgress'");

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_OwnerId_IsDaily_RankedPeriodStart",
                table: "SoloGames",
                columns: new[] { "OwnerId", "IsDaily", "RankedPeriodStart" });

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_RankedPeriodStart_IsDaily_Outcome_OwnerId",
                table: "SoloGames",
                columns: new[] { "RankedPeriodStart", "IsDaily", "Outcome", "OwnerId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [SoloGames] WHERE [IsDaily] = 1)
                    THROW 51000, 'Cannot roll back Daily Solo while daily runs exist.', 1;
                """);

            migrationBuilder.DropTable(
                name: "SoloDailyDeals");

            migrationBuilder.DropIndex(
                name: "IX_SoloGames_OwnerId",
                table: "SoloGames");

            migrationBuilder.DropIndex(
                name: "IX_SoloGames_OwnerId_IsDaily_RankedPeriodStart",
                table: "SoloGames");

            migrationBuilder.DropIndex(
                name: "IX_SoloGames_RankedPeriodStart_IsDaily_Outcome_OwnerId",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "IsDaily",
                table: "SoloGames");

            migrationBuilder.RenameColumn(
                name: "RankedPeriodStart",
                table: "SoloGames",
                newName: "WeeklyStart");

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
    }
}
