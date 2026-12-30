using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Joelitaire.Modules.Accounts.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.Sql("""
                INSERT dbo.AspNetRoles (Id, Name, NormalizedName)
                VALUES (N'joelitaire-administrator', N'Administrator', N'ADMINISTRATOR');

                CREATE TABLE dbo.AdminRoleChanges
                (
                    Id bigint IDENTITY PRIMARY KEY,
                    UserId nvarchar(450) NOT NULL,
                    Granted bit NOT NULL,
                    OperatorLogin nvarchar(128) NOT NULL,
                    OperatorUser nvarchar(128) NOT NULL,
                    ChangedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
                );

                CREATE ROLE JoelitaireAdminOperator;
                CREATE ROLE JoelitaireApiRuntime;

                EXEC(N'CREATE PROCEDURE dbo.SetJoelitaireAdministrator
                    @UserId nvarchar(450),
                    @Grant bit
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    DECLARE @RoleId nvarchar(450) = N''joelitaire-administrator'';

                    BEGIN TRANSACTION;

                    -- Serialize role updates, including the last-administrator check.
                    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WITH (UPDLOCK, HOLDLOCK) WHERE Id = @RoleId)
                        THROW 51001, ''The built-in administrator role is missing. Apply migrations.'', 1;

                    IF @Grant = 1 AND NOT EXISTS
                        (SELECT 1 FROM dbo.AspNetUsers WITH (UPDLOCK, HOLDLOCK)
                         WHERE Id = @UserId AND EmailConfirmed = 1 AND Email IS NOT NULL)
                        THROW 51002, ''The target account must exist and have a confirmed email.'', 1;

                    DECLARE @IsMember bit = CASE WHEN EXISTS
                        (SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId = @UserId AND RoleId = @RoleId)
                        THEN 1 ELSE 0 END;

                    IF @IsMember <> @Grant
                    BEGIN
                        IF @Grant = 1
                            INSERT dbo.AspNetUserRoles (UserId, RoleId) VALUES (@UserId, @RoleId);
                        ELSE
                        BEGIN
                            IF (SELECT COUNT(*) FROM dbo.AspNetUserRoles WHERE RoleId = @RoleId) <= 1
                                THROW 51003, ''Grant another administrator before revoking the last one.'', 1;
                            DELETE dbo.AspNetUserRoles WHERE UserId = @UserId AND RoleId = @RoleId;
                        END;

                        INSERT dbo.AdminRoleChanges (UserId, Granted, OperatorLogin, OperatorUser)
                        VALUES (@UserId, @Grant, ORIGINAL_LOGIN(), USER_NAME());
                    END;

                    COMMIT TRANSACTION;
                END;');

                GRANT EXECUTE ON OBJECT::dbo.SetJoelitaireAdministrator TO JoelitaireAdminOperator;
                DENY EXECUTE ON OBJECT::dbo.SetJoelitaireAdministrator TO JoelitaireApiRuntime;
                DENY INSERT, UPDATE, DELETE ON OBJECT::dbo.AspNetRoles TO JoelitaireApiRuntime;
                DENY INSERT, UPDATE, DELETE ON OBJECT::dbo.AspNetRoleClaims TO JoelitaireApiRuntime;
                DENY INSERT, UPDATE, DELETE ON OBJECT::dbo.AspNetUserRoles TO JoelitaireApiRuntime;
                DENY INSERT, UPDATE, DELETE ON OBJECT::dbo.AdminRoleChanges TO JoelitaireApiRuntime;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP PROCEDURE dbo.SetJoelitaireAdministrator;
                DROP TABLE dbo.AdminRoleChanges;
                DROP ROLE JoelitaireAdminOperator;
                DROP ROLE JoelitaireApiRuntime;
                """);

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetRoles");
        }
    }
}
