using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieCollection.Migrations
{

    public partial class AddFavoritesAndStatus : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsFavorite",
                table: "Movies",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "WatchStatus",
                table: "Movies",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsFavorite",
                table: "Movies");

            migrationBuilder.DropColumn(
                name: "WatchStatus",
                table: "Movies");
        }
    }
}
