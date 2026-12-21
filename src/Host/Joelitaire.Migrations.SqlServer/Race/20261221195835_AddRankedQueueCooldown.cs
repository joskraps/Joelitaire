using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Race.Migrations
{
    /// <inheritdoc />
    public partial class AddRankedQueueCooldown : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CooldownUntil",
                table: "RankedRaceQueue",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [RankedRaceQueue] WHERE [CooldownUntil] IS NOT NULL");
            migrationBuilder.DropColumn(
                name: "CooldownUntil",
                table: "RankedRaceQueue");
        }
    }
}
