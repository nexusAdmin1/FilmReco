using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FilmReco.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMarksAndSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FilmMarks",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TmdbId = table.Column<int>(type: "INTEGER", nullable: false),
                    Kind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Rating = table.Column<double>(type: "REAL", nullable: true),
                    MarkedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FilmMarks", x => new { x.UserId, x.TmdbId });
                    table.ForeignKey(
                        name: "FK_FilmMarks_Films_TmdbId",
                        column: x => x.TmdbId,
                        principalTable: "Films",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserSettings",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProviderIds = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSettings", x => x.UserId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FilmMarks_TmdbId",
                table: "FilmMarks",
                column: "TmdbId");

            migrationBuilder.CreateIndex(
                name: "IX_FilmMarks_UserId_Kind",
                table: "FilmMarks",
                columns: new[] { "UserId", "Kind" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FilmMarks");

            migrationBuilder.DropTable(
                name: "UserSettings");
        }
    }
}
