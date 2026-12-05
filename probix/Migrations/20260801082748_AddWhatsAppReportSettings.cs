using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddWhatsAppReportSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "whatsapp_report_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    company_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    company_logo_url = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    md_whatsapp_number = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    chairman_whatsapp_number = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    additional_numbers = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    report_enabled = table.Column<bool>(type: "bit", nullable: false),
                    report_time_hour = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_report_settings", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "whatsapp_report_settings");
        }
    }
}
