using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Noxy.NET.MediaPlayer.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225164243_AccountsRemoved : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ServerSetting_Role_DefaultRoleID",
            table: "ServerSetting");

        migrationBuilder.DropForeignKey(
            name: "FK_User_Role_RoleID",
            table: "User");

        migrationBuilder.DropTable(
            name: "ExternalLogin");

        migrationBuilder.DropTable(
            name: "Invite");

        migrationBuilder.DropTable(
            name: "RefreshToken");

        migrationBuilder.DropTable(
            name: "Role");

        migrationBuilder.DropIndex(
            name: "IX_User_Email",
            table: "User");

        migrationBuilder.DropIndex(
            name: "IX_User_RoleID",
            table: "User");

        migrationBuilder.DropIndex(
            name: "IX_User_State",
            table: "User");

        migrationBuilder.DropIndex(
            name: "IX_ServerSetting_DefaultRoleID",
            table: "ServerSetting");

        migrationBuilder.DropColumn(
            name: "InviteID",
            table: "User");

        migrationBuilder.DropColumn(
            name: "IsEmailVerified",
            table: "User");

        migrationBuilder.DropColumn(
            name: "PasswordHash",
            table: "User");

        migrationBuilder.DropColumn(
            name: "RoleID",
            table: "User");

        migrationBuilder.DropColumn(
            name: "State",
            table: "User");

        migrationBuilder.DropColumn(
            name: "TimeRemoved",
            table: "User");

        migrationBuilder.DropColumn(
            name: "DefaultRoleID",
            table: "ServerSetting");

        migrationBuilder.DropColumn(
            name: "RegistrationMode",
            table: "ServerSetting");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "InviteID",
            table: "User",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsEmailVerified",
            table: "User",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "PasswordHash",
            table: "User",
            type: "TEXT",
            maxLength: 512,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "RoleID",
            table: "User",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "State",
            table: "User",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "TimeRemoved",
            table: "User",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "DefaultRoleID",
            table: "ServerSetting",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "RegistrationMode",
            table: "ServerSetting",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "ExternalLogin",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                Provider = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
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

        migrationBuilder.CreateTable(
            name: "Role",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                NameKey = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                Rights = table.Column<int>(type: "INTEGER", nullable: false),
                TimeCreated = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Role", x => x.ID);
            });

        migrationBuilder.CreateIndex(
            name: "IX_User_Email",
            table: "User",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_User_RoleID",
            table: "User",
            column: "RoleID");

        migrationBuilder.CreateIndex(
            name: "IX_User_State",
            table: "User",
            column: "State");

        migrationBuilder.CreateIndex(
            name: "IX_ServerSetting_DefaultRoleID",
            table: "ServerSetting",
            column: "DefaultRoleID");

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
            name: "IX_Role_NameKey",
            table: "Role",
            column: "NameKey",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Role_TimeCreated",
            table: "Role",
            column: "TimeCreated");

        migrationBuilder.AddForeignKey(
            name: "FK_ServerSetting_Role_DefaultRoleID",
            table: "ServerSetting",
            column: "DefaultRoleID",
            principalTable: "Role",
            principalColumn: "ID",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_User_Role_RoleID",
            table: "User",
            column: "RoleID",
            principalTable: "Role",
            principalColumn: "ID",
            onDelete: ReferentialAction.Restrict);
    }
}
