using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Race.Migrations
{
    /// <inheritdoc />
    public partial class AddRankedRace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRanked",
                table: "RaceRooms",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RankedWinner",
                table: "RaceRooms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RankedRaceQueue",
                columns: table => new
                {
                    Position = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlayerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    OfferId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReadyUntil = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Accepted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RankedRaceQueue", x => x.Position);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RaceRooms_IsRanked_StartsAt",
                table: "RaceRooms",
                columns: new[] { "IsRanked", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RankedRaceQueue_OfferId",
                table: "RankedRaceQueue",
                column: "OfferId");

            migrationBuilder.CreateIndex(
                name: "IX_RankedRaceQueue_PlayerId",
                table: "RankedRaceQueue",
                column: "PlayerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RankedRaceQueue");

            migrationBuilder.DropIndex(
                name: "IX_RaceRooms_IsRanked_StartsAt",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "IsRanked",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "RankedWinner",
                table: "RaceRooms");
        }
    }
}
