using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FilmReco.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFilmOverview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Overview",
                table: "Films",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Overview",
                table: "Films");
        }
    }
}
