using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Race.Migrations
{
    /// <inheritdoc />
    public partial class CreateRaceRooms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RaceRooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    GuestId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    DrawCount = table.Column<int>(type: "int", nullable: false),
                    CountdownMinutes = table.Column<int>(type: "int", nullable: true),
                    GuaranteedSolvable = table.Column<bool>(type: "bit", nullable: false),
                    HostReady = table.Column<bool>(type: "bit", nullable: false),
                    GuestReady = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RaceRooms", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RaceRooms");
        }
    }
}
