using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Race.Migrations
{
    /// <inheritdoc />
    public partial class AddPrivateCoop : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CoopRooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    GuestId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    HostReady = table.Column<bool>(type: "bit", nullable: false),
                    GuestReady = table.Column<bool>(type: "bit", nullable: false),
                    HostTurn = table.Column<bool>(type: "bit", nullable: false),
                    HostConcedes = table.Column<bool>(type: "bit", nullable: false),
                    GuestConcedes = table.Column<bool>(type: "bit", nullable: false),
                    HostContact = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    GuestContact = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TurnStartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NextCheckAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    BoardState = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoopRooms", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CoopRooms_GuestId_CompletedAt",
                table: "CoopRooms",
                columns: new[] { "GuestId", "CompletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CoopRooms_HostId_CompletedAt",
                table: "CoopRooms",
                columns: new[] { "HostId", "CompletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CoopRooms_NextCheckAt",
                table: "CoopRooms",
                column: "NextCheckAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CoopRooms");
        }
    }
}
