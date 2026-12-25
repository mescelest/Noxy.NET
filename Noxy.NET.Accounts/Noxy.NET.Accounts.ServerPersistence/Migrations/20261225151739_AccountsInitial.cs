using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Noxy.NET.Accounts.ServerPersistence.Migrations;

/// <inheritdoc />
public partial class _20261225151739_AccountsInitial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "App",
            columns: table => new
            {
                Key = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                RegistrationMode = table.Column<int>(type: "INTEGER", nullable: false),
                DefaultRoleID = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_App", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "User",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                IsEmailVerified = table.Column<bool>(type: "INTEGER", nullable: false),
                PasswordHash = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                IsBanned = table.Column<bool>(type: "INTEGER", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_User", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "Role",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                AppKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false, collation: "NOCASE"),
                Rights = table.Column<int>(type: "INTEGER", nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Role", x => x.ID);
                table.ForeignKey(
                    name: "FK_Role_App_AppKey",
                    column: x => x.AppKey,
                    principalTable: "App",
                    principalColumn: "Key",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ExternalLogin",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                Provider = table.Column<int>(type: "INTEGER", nullable: false),
                ProviderKey = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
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
                AppKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                EmailBound = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                CodeHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                CreatedByUserID = table.Column<Guid>(type: "TEXT", nullable: false),
                TimeExpires = table.Column<DateTime>(type: "TEXT", nullable: false),
                TimeRevoked = table.Column<DateTime>(type: "TEXT", nullable: true),
                UsedByUserID = table.Column<Guid>(type: "TEXT", nullable: true),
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
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RefreshToken",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                AppKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                TokenHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                TimeExpires = table.Column<DateTime>(type: "TEXT", nullable: false),
                TimeRevoked = table.Column<DateTime>(type: "TEXT", nullable: true),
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

        migrationBuilder.CreateTable(
            name: "Request",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                AppKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Request", x => x.ID);
                table.ForeignKey(
                    name: "FK_Request_User_UserID",
                    column: x => x.UserID,
                    principalTable: "User",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Membership",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                AppKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                RoleID = table.Column<Guid>(type: "TEXT", nullable: true),
                IsDataDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Membership", x => x.ID);
                table.ForeignKey(
                    name: "FK_Membership_Role_RoleID",
                    column: x => x.RoleID,
                    principalTable: "Role",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Membership_User_UserID",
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
            name: "IX_Membership_RoleID",
            table: "Membership",
            column: "RoleID");

        migrationBuilder.CreateIndex(
            name: "IX_Membership_TimeCreated",
            table: "Membership",
            column: "TimeCreated");

        migrationBuilder.CreateIndex(
            name: "IX_Membership_UserID_AppKey",
            table: "Membership",
            columns: new[] { "UserID", "AppKey" },
            unique: true);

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
            name: "IX_Request_TimeCreated",
            table: "Request",
            column: "TimeCreated");

        migrationBuilder.CreateIndex(
            name: "IX_Request_UserID_AppKey",
            table: "Request",
            columns: new[] { "UserID", "AppKey" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Role_AppKey_Name",
            table: "Role",
            columns: new[] { "AppKey", "Name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Role_TimeCreated",
            table: "Role",
            column: "TimeCreated");

        migrationBuilder.CreateIndex(
            name: "IX_User_Email",
            table: "User",
            column: "Email",
            unique: true);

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
            name: "Invite");

        migrationBuilder.DropTable(
            name: "Membership");

        migrationBuilder.DropTable(
            name: "RefreshToken");

        migrationBuilder.DropTable(
            name: "Request");

        migrationBuilder.DropTable(
            name: "Role");

        migrationBuilder.DropTable(
            name: "User");

        migrationBuilder.DropTable(
            name: "App");
    }
}
