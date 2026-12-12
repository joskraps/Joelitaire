using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Race.Migrations
{
    /// <inheritdoc />
    public partial class SaveBotMatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BotMatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DrawCount = table.Column<int>(type: "int", nullable: false),
                    CountdownMinutes = table.Column<int>(type: "int", nullable: true),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Winner = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DecidedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PlayerStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BotStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PlayerScore = table.Column<long>(type: "bigint", nullable: false),
                    BotScore = table.Column<long>(type: "bigint", nullable: false),
                    PlayerMilliseconds = table.Column<long>(type: "bigint", nullable: true),
                    BotMilliseconds = table.Column<long>(type: "bigint", nullable: true),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    State = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BotMatches", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BotMatches_Active_DueAt",
                table: "BotMatches",
                columns: new[] { "Active", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BotMatches_OwnerId_Active",
                table: "BotMatches",
                columns: new[] { "OwnerId", "Active" },
                unique: true,
                filter: "[Active] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_BotMatches_OwnerId_CompletedAt",
                table: "BotMatches",
                columns: new[] { "OwnerId", "CompletedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BotMatches");
        }
    }
}
