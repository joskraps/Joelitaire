using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Solo.Migrations
{
    /// <inheritdoc />
    public partial class AddSoloBadgeAwards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SoloBadgeAwards",
                columns: table => new
                {
                    OwnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    BadgeId = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    GameId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EarnedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoloBadgeAwards", x => new { x.OwnerId, x.BadgeId });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SoloBadgeAwards");
        }
    }
}
