using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Race.Migrations
{
    /// <inheritdoc />
    public partial class SavePlayerExhibition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CompletedAt",
                table: "RaceRooms",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "GuestContact",
                table: "RaceRooms",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "HostContact",
                table: "RaceRooms",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MatchState",
                table: "RaceRooms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextUpdateAt",
                table: "RaceRooms",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartsAt",
                table: "RaceRooms",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RaceRooms_NextUpdateAt",
                table: "RaceRooms",
                column: "NextUpdateAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RaceRooms_NextUpdateAt",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "GuestContact",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "HostContact",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "MatchState",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "NextUpdateAt",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "StartsAt",
                table: "RaceRooms");
        }
    }
}
