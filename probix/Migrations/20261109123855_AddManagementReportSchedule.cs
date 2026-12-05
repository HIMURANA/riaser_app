using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddManagementReportSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "mgmt_daily_enabled",
                table: "whatsapp_report_settings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "mgmt_monthly_enabled",
                table: "whatsapp_report_settings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "mgmt_report_hour",
                table: "whatsapp_report_settings",
                type: "int",
                nullable: false,
                defaultValue: 9);

            migrationBuilder.AddColumn<int>(
                name: "mgmt_weekly_day",
                table: "whatsapp_report_settings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "mgmt_weekly_enabled",
                table: "whatsapp_report_settings",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "mgmt_daily_enabled",
                table: "whatsapp_report_settings");

            migrationBuilder.DropColumn(
                name: "mgmt_monthly_enabled",
                table: "whatsapp_report_settings");

            migrationBuilder.DropColumn(
                name: "mgmt_report_hour",
                table: "whatsapp_report_settings");

            migrationBuilder.DropColumn(
                name: "mgmt_weekly_day",
                table: "whatsapp_report_settings");

            migrationBuilder.DropColumn(
                name: "mgmt_weekly_enabled",
                table: "whatsapp_report_settings");
        }
    }
}
