using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Accounts.Migrations
{
    /// <inheritdoc />
    public partial class GrantInitialSupporterPack : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO [AspNetUserClaims] ([UserId], [ClaimType], [ClaimValue])
                SELECT [Id], N'joelitaire:supporter_pack', N'illustrated_decks'
                FROM [AspNetUsers]
                WHERE [NormalizedUserName] = N'JOSKRAPS2'
                    AND NOT EXISTS (
                        SELECT 1 FROM [AspNetUserClaims]
                        WHERE [UserId] = [AspNetUsers].[Id]
                            AND [ClaimType] = N'joelitaire:supporter_pack'
                            AND [ClaimValue] = N'illustrated_decks');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Preserve account access when rolling back application code.
        }
    }
}
