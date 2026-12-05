using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddHeroSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "hero_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    mode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    video_path = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    poster_path = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    slide_interval_seconds = table.Column<int>(type: "int", nullable: false),
                    eyebrow_en = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    eyebrow_bn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    title_en = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    title_bn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    subtitle_en = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    subtitle_bn = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hero_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "hero_slides",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    image_path = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    alt_en = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    alt_bn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hero_slides", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "hero_settings");

            migrationBuilder.DropTable(
                name: "hero_slides");
        }
    }
}
