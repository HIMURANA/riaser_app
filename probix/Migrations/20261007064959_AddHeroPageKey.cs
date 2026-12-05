using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddHeroPageKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "page_key",
                table: "hero_slides",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "home");

            migrationBuilder.AddColumn<string>(
                name: "page_key",
                table: "hero_settings",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "home");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "page_key",
                table: "hero_slides");

            migrationBuilder.DropColumn(
                name: "page_key",
                table: "hero_settings");
        }
    }
}
