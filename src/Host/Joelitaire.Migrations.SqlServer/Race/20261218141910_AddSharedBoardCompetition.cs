using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Race.Migrations
{
    /// <inheritdoc />
    public partial class AddSharedBoardCompetition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Competitive",
                table: "CoopRooms",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ConsecutivePasses",
                table: "CoopRooms",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "DecidedBy",
                table: "CoopRooms",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FoundationAwards",
                table: "CoopRooms",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "GuestScore",
                table: "CoopRooms",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "HostScore",
                table: "CoopRooms",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "IdleRecycles",
                table: "CoopRooms",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "WasteAwards",
                table: "CoopRooms",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "Winner",
                table: "CoopRooms",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Competitive",
                table: "CoopRooms");

            migrationBuilder.DropColumn(
                name: "ConsecutivePasses",
                table: "CoopRooms");

            migrationBuilder.DropColumn(
                name: "DecidedBy",
                table: "CoopRooms");

            migrationBuilder.DropColumn(
                name: "FoundationAwards",
                table: "CoopRooms");

            migrationBuilder.DropColumn(
                name: "GuestScore",
                table: "CoopRooms");

            migrationBuilder.DropColumn(
                name: "HostScore",
                table: "CoopRooms");

            migrationBuilder.DropColumn(
                name: "IdleRecycles",
                table: "CoopRooms");

            migrationBuilder.DropColumn(
                name: "WasteAwards",
                table: "CoopRooms");

            migrationBuilder.DropColumn(
                name: "Winner",
                table: "CoopRooms");
        }
    }
}
