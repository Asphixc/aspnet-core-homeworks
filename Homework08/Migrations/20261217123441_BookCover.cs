using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homework08.Migrations;

/// <inheritdoc />
public partial class _20261217123441_BookCover : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte[]>(
            name: "Photo",
            table: "Books",
            type: "BLOB",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PhotoContentType",
            table: "Books",
            type: "TEXT",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Photo",
            table: "Books");

        migrationBuilder.DropColumn(
            name: "PhotoContentType",
            table: "Books");
    }
}
