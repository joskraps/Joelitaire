using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Race.Migrations
{
    /// <inheritdoc />
    public partial class ApplyRaceScoringCutover : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "StartedBeforeScoringCutover",
                table: "RaceRooms",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<long>(
                name: "PlayerScore",
                table: "BotMatches",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<long>(
                name: "BotScore",
                table: "BotMatches",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<bool>(
                name: "StartedBeforeScoringCutover",
                table: "BotMatches",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE [BotMatches] SET [StartedBeforeScoringCutover] = 1
                WHERE [Active] = 1 AND [CompletedAt] IS NULL;

                UPDATE [RaceRooms] SET [StartedBeforeScoringCutover] = 1
                WHERE [StartsAt] IS NOT NULL AND [CompletedAt] IS NULL;

                UPDATE [RaceCommandReceipts]
                SET [Response] = JSON_MODIFY(JSON_MODIFY([Response], '$.Game.Score', NULL), '$.BotScore', NULL)
                WHERE [MatchId] IN (SELECT [Id] FROM [BotMatches] WHERE [Active] = 0 OR [CompletedAt] IS NOT NULL);

                UPDATE [RaceCommandReceipts]
                SET [Response] = JSON_MODIFY(JSON_MODIFY([Response], '$.Game.Score', NULL), '$.OpponentScore', NULL)
                WHERE [MatchId] IN (SELECT [Id] FROM [RaceRooms] WHERE [CompletedAt] IS NOT NULL);

                UPDATE [BotMatches]
                SET [PlayerScore] = NULL, [BotScore] = NULL,
                    [State] = JSON_MODIFY(JSON_MODIFY(JSON_MODIFY(JSON_MODIFY([State],
                        '$.Player.Score', NULL), '$.Bot.Score', NULL),
                        '$.Player.Undo', JSON_QUERY('[]')), '$.Bot.Undo', JSON_QUERY('[]'))
                WHERE [Active] = 0 OR [CompletedAt] IS NOT NULL;

                UPDATE [RaceRooms]
                SET [MatchState] = JSON_MODIFY(JSON_MODIFY(JSON_MODIFY(JSON_MODIFY([MatchState],
                        '$.Host.Score', NULL), '$.Guest.Score', NULL),
                        '$.Host.Undo', JSON_QUERY('[]')), '$.Guest.Undo', JSON_QUERY('[]'))
                WHERE [CompletedAt] IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartedBeforeScoringCutover",
                table: "RaceRooms");

            migrationBuilder.DropColumn(
                name: "StartedBeforeScoringCutover",
                table: "BotMatches");

            migrationBuilder.AlterColumn<long>(
                name: "PlayerScore",
                table: "BotMatches",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "BotScore",
                table: "BotMatches",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);
        }
    }
}
