using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceRiskAndPayrollDeductionSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "danger_absent_days",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "danger_late_count",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "danger_rate_threshold",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "late_count_per_deduction_day",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "very_good_late_count",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "very_good_rate_threshold",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "warning_absent_days",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "warning_late_count",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "warning_rate_threshold",
                table: "time_clock_settings",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "danger_absent_days",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "danger_late_count",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "danger_rate_threshold",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "late_count_per_deduction_day",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "very_good_late_count",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "very_good_rate_threshold",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "warning_absent_days",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "warning_late_count",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "warning_rate_threshold",
                table: "time_clock_settings");
        }
    }
}
