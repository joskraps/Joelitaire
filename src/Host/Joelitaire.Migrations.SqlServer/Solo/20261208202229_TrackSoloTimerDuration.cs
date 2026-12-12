using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Solo.Migrations
{
    /// <inheritdoc />
    public partial class TrackSoloTimerDuration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TimerMinutes",
                table: "SoloGames",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimerMinutes",
                table: "SoloGames");
        }
    }
}
