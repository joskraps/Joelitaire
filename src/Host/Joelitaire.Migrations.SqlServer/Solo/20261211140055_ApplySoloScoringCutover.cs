using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Solo.Migrations
{
    /// <inheritdoc />
    public partial class ApplySoloScoringCutover : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "StartedBeforeScoringCutover",
                table: "SoloGames",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE [SoloGames] SET [StartedBeforeScoringCutover] = 1
                WHERE [Outcome] = 'inProgress';

                UPDATE [SoloCommandReceipts]
                SET [Response] = JSON_MODIFY([Response], '$.Score', NULL)
                WHERE [GameId] IN (SELECT [Id] FROM [SoloGames] WHERE [Outcome] <> 'inProgress');

                UPDATE [SoloGames]
                SET [Score] = NULL,
                    [State] = JSON_MODIFY(JSON_MODIFY([State], '$.RawScore', NULL), '$.ScoreHistory', NULL)
                WHERE [Outcome] <> 'inProgress';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartedBeforeScoringCutover",
                table: "SoloGames");
        }
    }
}
