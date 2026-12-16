using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence.Migrations;

/// <inheritdoc />
public partial class _20261216125946_ServerPublications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Publication",
            columns: table => new
            {
                ID = table.Column<Guid>(type: "TEXT", nullable: false),
                OwnerID = table.Column<Guid>(type: "TEXT", nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false),
                RootID = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                IsWithdrawn = table.Column<bool>(type: "INTEGER", nullable: false),
                LatestVersion = table.Column<int>(type: "INTEGER", nullable: false),
                TimePublished = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Publication", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "PublicationVersion",
            columns: table => new
            {
                PublicationID = table.Column<Guid>(type: "TEXT", nullable: false),
                Number = table.Column<int>(type: "INTEGER", nullable: false),
                AuthorID = table.Column<Guid>(type: "TEXT", nullable: false),
                Json = table.Column<string>(type: "TEXT", nullable: false),
                TimePublished = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PublicationVersion", x => new { x.PublicationID, x.Number });
            });

        migrationBuilder.CreateTable(
            name: "Publisher",
            columns: table => new
            {
                UserID = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                NameNormalized = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Publisher", x => x.UserID);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Publication_OwnerID_Kind_RootID",
            table: "Publication",
            columns: new[] { "OwnerID", "Kind", "RootID" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Publisher_NameNormalized",
            table: "Publisher",
            column: "NameNormalized",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Publication");

        migrationBuilder.DropTable(
            name: "PublicationVersion");

        migrationBuilder.DropTable(
            name: "Publisher");
    }
}
