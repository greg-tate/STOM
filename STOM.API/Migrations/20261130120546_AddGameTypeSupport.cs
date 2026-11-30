using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace STOM.API.Migrations;

/// <inheritdoc />
public partial class _20261130120546_AddGameTypeSupport : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "GameTypeId",
            table: "Games",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "Status",
            table: "Games",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateTable(
            name: "GameTypes",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ScoringFormat = table.Column<string>(type: "nvarchar(max)", nullable: false),
                RulesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GameTypes", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Games_GameTypeId",
            table: "Games",
            column: "GameTypeId");

        migrationBuilder.AddForeignKey(
            name: "FK_Games_GameTypes_GameTypeId",
            table: "Games",
            column: "GameTypeId",
            principalTable: "GameTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Games_GameTypes_GameTypeId",
            table: "Games");

        migrationBuilder.DropTable(
            name: "GameTypes");

        migrationBuilder.DropIndex(
            name: "IX_Games_GameTypeId",
            table: "Games");

        migrationBuilder.DropColumn(
            name: "GameTypeId",
            table: "Games");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "Games");
    }
}
