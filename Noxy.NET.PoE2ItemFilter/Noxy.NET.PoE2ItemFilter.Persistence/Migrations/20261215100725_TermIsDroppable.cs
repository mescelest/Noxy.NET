using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Noxy.NET.PoE2ItemFilter.Persistence.Migrations;

/// <inheritdoc />
public partial class TermIsDroppable : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsDroppable",
            table: "Terms",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsDroppable",
            table: "Terms");
    }
}
