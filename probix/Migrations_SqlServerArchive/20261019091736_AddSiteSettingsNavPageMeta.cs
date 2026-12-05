using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddSiteSettingsNavPageMeta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "nav_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    location = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    parent_id = table.Column<int>(type: "int", nullable: true),
                    label_en = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    label_bn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    description_en = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    description_bn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    href = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    icon = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    new_tab = table.Column<bool>(type: "bit", nullable: false),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nav_items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "page_meta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    page_key = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    seo_title_en = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    seo_title_bn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    seo_description_en = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    seo_description_bn = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    og_image = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    eyebrow_en = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    eyebrow_bn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    title_en = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    title_bn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    subtitle_en = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    subtitle_bn = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    intro_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    intro_bn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_page_meta", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "site_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    company_name_en = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    company_name_bn = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    footer_about_en = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    footer_about_bn = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    footer_tagline_en = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    footer_tagline_bn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    address_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    address_bn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    advisor_phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    whatsapp_number = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    map_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    logo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    default_og_image = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    phones_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    socials_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    hours_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_settings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_nav_items_location_parent_id_serial_no",
                table: "nav_items",
                columns: new[] { "location", "parent_id", "serial_no" });

            migrationBuilder.CreateIndex(
                name: "IX_page_meta_page_key",
                table: "page_meta",
                column: "page_key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "nav_items");

            migrationBuilder.DropTable(
                name: "page_meta");

            migrationBuilder.DropTable(
                name: "site_settings");
        }
    }
}
