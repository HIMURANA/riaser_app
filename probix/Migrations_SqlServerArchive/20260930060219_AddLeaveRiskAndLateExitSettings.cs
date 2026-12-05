using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaveRiskAndLateExitSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "danger_leave_days",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "late_exit_grace_time",
                table: "time_clock_settings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "warning_leave_days",
                table: "time_clock_settings",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "danger_leave_days",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "late_exit_grace_time",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "warning_leave_days",
                table: "time_clock_settings");
        }
    }
}
