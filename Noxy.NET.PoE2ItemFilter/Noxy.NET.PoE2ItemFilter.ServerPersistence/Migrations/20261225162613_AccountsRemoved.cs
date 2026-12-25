using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Migrations;

/// <inheritdoc />
public partial class _20261225162613_AccountsRemoved : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ExternalLogin");

        migrationBuilder.DropTable(
            name: "Invite");

        migrationBuilder.DropTable(
            name: "RefreshToken");

        migrationBuilder.DropTable(
            name: "ServerSetting");

        migrationBuilder.DropTable(
            name: "User");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ServerSetting",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                RegistrationMode = table.Column<int>(type: "INTEGER", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServerSetting", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "User",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                InviteID = table.Column<Guid>(type: "TEXT", nullable: true),
                IsEmailVerified = table.Column<bool>(type: "INTEGER", nullable: false),
                PasswordHash = table.Column<string>(type: "TEXT", maxLength: 512, nullable: true),
                RoleID = table.Column<Guid>(type: "TEXT", nullable: true),
                State = table.Column<int>(type: "INTEGER", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false),
                TimeRemoved = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_User", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "ExternalLogin",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                Provider = table.Column<int>(type: "INTEGER", nullable: false),
                ProviderKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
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
                CreatedByUserID = table.Column<Guid>(type: "TEXT", nullable: false),
                CodeHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                EmailBound = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false),
                TimeExpires = table.Column<DateTime>(type: "TEXT", nullable: false),
                TimeRevoked = table.Column<DateTime>(type: "TEXT", nullable: true),
                UsedByUserID = table.Column<Guid>(type: "TEXT", nullable: true)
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
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false),
                TimeExpires = table.Column<DateTime>(type: "TEXT", nullable: false),
                TimeRevoked = table.Column<DateTime>(type: "TEXT", nullable: true),
                TokenHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false)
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
            name: "IX_ServerSetting_TimeCreated",
            table: "ServerSetting",
            column: "TimeCreated");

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
}
