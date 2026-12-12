using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Solo.Migrations
{
    /// <inheritdoc />
    public partial class AddSoloSettingsAndScore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "Deadline",
                table: "SoloGames",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DrawCount",
                table: "SoloGames",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<long>(
                name: "Score",
                table: "SoloGames",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TimedOut",
                table: "SoloGames",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_SoloGames_Outcome_Deadline",
                table: "SoloGames",
                columns: new[] { "Outcome", "Deadline" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SoloGames_Outcome_Deadline",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "Deadline",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "DrawCount",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "Score",
                table: "SoloGames");

            migrationBuilder.DropColumn(
                name: "TimedOut",
                table: "SoloGames");
        }
    }
}
