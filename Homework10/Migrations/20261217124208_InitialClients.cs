using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Homework10.Migrations;

/// <inheritdoc />
public partial class _20261217124208_InitialClients : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Clients",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Inn = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Type = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clients", x => x.Id);
                table.CheckConstraint("CK_Client_Type", "[Type] IN (1, 2)");
            });

        migrationBuilder.CreateTable(
            name: "Founders",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Inn = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                FullName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Founders", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ClientFounders",
            columns: table => new
            {
                ClientsId = table.Column<int>(type: "int", nullable: false),
                FoundersId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ClientFounders", x => new { x.ClientsId, x.FoundersId });
                table.ForeignKey(
                    name: "FK_ClientFounders_Clients_ClientsId",
                    column: x => x.ClientsId,
                    principalTable: "Clients",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ClientFounders_Founders_FoundersId",
                    column: x => x.FoundersId,
                    principalTable: "Founders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ClientFounders_FoundersId",
            table: "ClientFounders",
            column: "FoundersId");

        migrationBuilder.CreateIndex(
            name: "IX_Clients_Inn",
            table: "Clients",
            column: "Inn",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Founders_Inn",
            table: "Founders",
            column: "Inn",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ClientFounders");

        migrationBuilder.DropTable(
            name: "Clients");

        migrationBuilder.DropTable(
            name: "Founders");
    }
}
