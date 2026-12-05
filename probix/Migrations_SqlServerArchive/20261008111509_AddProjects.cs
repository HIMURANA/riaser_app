using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "project_inquiries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    project_id = table.Column<int>(type: "int", nullable: false),
                    project_title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    inquiry_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_inquiries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "projects",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    slug = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    title_en = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    title_bn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    tagline_en = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    tagline_bn = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    summary_en = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    summary_bn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    project_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    location_en = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    location_bn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    address_en = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    address_bn = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    map_url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    hero_image = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    hero_video = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    theme_color = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    land_size = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    apartment_size = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    building_size = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    bedrooms = table.Column<int>(type: "int", nullable: true),
                    bathrooms = table.Column<int>(type: "int", nullable: true),
                    balconies = table.Column<int>(type: "int", nullable: true),
                    has_parking = table.Column<bool>(type: "bit", nullable: false),
                    handover_en = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    handover_bn = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    starting_price = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    price_note_en = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    price_note_bn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    brochure_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    contact_phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    contact_whatsapp = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    specs_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    distances_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    floor_plans_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    gallery_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    highlights_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    meta_description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    is_featured = table.Column<bool>(type: "bit", nullable: false),
                    serial_no = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_projects", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "project_inquiries");

            migrationBuilder.DropTable(
                name: "projects");
        }
    }
}
