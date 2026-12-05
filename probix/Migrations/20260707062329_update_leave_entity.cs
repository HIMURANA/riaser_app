using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class update_leave_entity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "allocated_leave_mins",
                table: "leave_balance");

            migrationBuilder.DropColumn(
                name: "remaining_leave_mins",
                table: "leave_balance");

            migrationBuilder.DropColumn(
                name: "total_leave_duration_mins",
                table: "leave");

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_leave_days",
                table: "leave_balance",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "remaining_leave_days",
                table: "leave_balance",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "total_leave_duration_days",
                table: "leave",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "allocated_leave_days",
                table: "leave_balance");

            migrationBuilder.DropColumn(
                name: "remaining_leave_days",
                table: "leave_balance");

            migrationBuilder.DropColumn(
                name: "total_leave_duration_days",
                table: "leave");

            migrationBuilder.AddColumn<int>(
                name: "allocated_leave_mins",
                table: "leave_balance",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "remaining_leave_mins",
                table: "leave_balance",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "total_leave_duration_mins",
                table: "leave",
                type: "int",
                nullable: true);
        }
    }
}
