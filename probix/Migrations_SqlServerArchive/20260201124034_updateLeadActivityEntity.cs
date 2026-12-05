using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class updateLeadActivityEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "assign_to",
                table: "lead_activities",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 10,
                column: "name",
                value: "Head of Product");

            migrationBuilder.UpdateData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "access_level", "department_id", "name" },
                values: new object[] { 4, 4, "QC Supervisor" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "assign_to",
                table: "lead_activities");

            migrationBuilder.UpdateData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 10,
                column: "name",
                value: "QC Supervisor");

            migrationBuilder.UpdateData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "access_level", "department_id", "name" },
                values: new object[] { 5, 3, "Head of Product" });
        }
    }
}
