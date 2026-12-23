using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Noxy.NET.IdleGame.ServerPersistence.Migrations;

/// <inheritdoc />
public partial class _20261223214652_IdleGameInitial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Game",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                Gold = table.Column<long>(type: "INTEGER", nullable: false),
                Version = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Game", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "User",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                IsEmailVerified = table.Column<bool>(type: "INTEGER", nullable: false),
                PasswordHash = table.Column<string>(type: "TEXT", maxLength: 512, nullable: true),
                RoleID = table.Column<Guid>(type: "TEXT", nullable: true),
                State = table.Column<int>(type: "INTEGER", nullable: false),
                TimeRemoved = table.Column<DateTime>(type: "TEXT", nullable: true),
                InviteID = table.Column<Guid>(type: "TEXT", nullable: true),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_User", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "GameBuilding",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                GameID = table.Column<Guid>(type: "TEXT", nullable: false),
                X = table.Column<int>(type: "INTEGER", nullable: false),
                Y = table.Column<int>(type: "INTEGER", nullable: false),
                Level = table.Column<int>(type: "INTEGER", nullable: false),
                CycleStarted = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GameBuilding", x => x.ID);
                table.ForeignKey(
                    name: "FK_GameBuilding_Game_GameID",
                    column: x => x.GameID,
                    principalTable: "Game",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GameWorker",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                GameID = table.Column<Guid>(type: "TEXT", nullable: false),
                BuildingID = table.Column<Guid>(type: "TEXT", nullable: true),
                CycleStarted = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GameWorker", x => x.ID);
                table.ForeignKey(
                    name: "FK_GameWorker_Game_GameID",
                    column: x => x.GameID,
                    principalTable: "Game",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ExternalLogin",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                Provider = table.Column<int>(type: "INTEGER", nullable: false),
                ProviderKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExternalLogin", x => x.ID);
                table.ForeignKey(
                    name: "FK_ExternalLogin_User_UserID",
                    column: x => x.UserID,
                    principalTable: "User",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Invite",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                EmailBound = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                CodeHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                CreatedByUserID = table.Column<Guid>(type: "TEXT", nullable: false),
                TimeExpires = table.Column<DateTime>(type: "TEXT", nullable: false),
                UsedByUserID = table.Column<Guid>(type: "TEXT", nullable: true),
                TimeRevoked = table.Column<DateTime>(type: "TEXT", nullable: true),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Invite", x => x.ID);
                table.ForeignKey(
                    name: "FK_Invite_User_CreatedByUserID",
                    column: x => x.CreatedByUserID,
                    principalTable: "User",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RefreshToken",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                TokenHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                TimeExpires = table.Column<DateTime>(type: "TEXT", nullable: false),
                TimeRevoked = table.Column<DateTime>(type: "TEXT", nullable: true),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshToken", x => x.ID);
                table.ForeignKey(
                    name: "FK_RefreshToken_User_UserID",
                    column: x => x.UserID,
                    principalTable: "User",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExternalLogin_Provider_ProviderKey",
            table: "ExternalLogin",
            columns: new[] { "Provider", "ProviderKey" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExternalLogin_TimeCreated",
            table: "ExternalLogin",
            column: "TimeCreated");

        migrationBuilder.CreateIndex(
            name: "IX_ExternalLogin_UserID",
            table: "ExternalLogin",
            column: "UserID");

        migrationBuilder.CreateIndex(
            name: "IX_Game_UserID",
            table: "Game",
            column: "UserID",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_GameBuilding_GameID",
            table: "GameBuilding",
            column: "GameID");

        migrationBuilder.CreateIndex(
            name: "IX_GameWorker_GameID",
            table: "GameWorker",
            column: "GameID");

        migrationBuilder.CreateIndex(
            name: "IX_Invite_CodeHash",
            table: "Invite",
            column: "CodeHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Invite_CreatedByUserID",
            table: "Invite",
            column: "CreatedByUserID");

        migrationBuilder.CreateIndex(
            name: "IX_Invite_TimeCreated",
            table: "Invite",
            column: "TimeCreated");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshToken_TimeCreated",
            table: "RefreshToken",
            column: "TimeCreated");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshToken_TokenHash",
            table: "RefreshToken",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshToken_UserID",
            table: "RefreshToken",
            column: "UserID");

        migrationBuilder.CreateIndex(
            name: "IX_User_Email",
            table: "User",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_User_State",
            table: "User",
            column: "State");

        migrationBuilder.CreateIndex(
            name: "IX_User_TimeCreated",
            table: "User",
            column: "TimeCreated");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExternalLogin");

        migrationBuilder.DropTable(
            name: "GameBuilding");

        migrationBuilder.DropTable(
            name: "GameWorker");

        migrationBuilder.DropTable(
            name: "Invite");

        migrationBuilder.DropTable(
            name: "RefreshToken");

        migrationBuilder.DropTable(
            name: "Game");

        migrationBuilder.DropTable(
            name: "User");
    }
}
