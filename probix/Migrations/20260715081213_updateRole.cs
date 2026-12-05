using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class updateRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "access_level", "created_at", "created_by", "department_id", "name", "updated_at", "updated_by" },
                values: new object[] { 19, 0, 0L, 0, 4, "SEO Expert", null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "access_level", "created_at", "created_by", "department_id", "name", "updated_at", "updated_by" },
                values: new object[] { 15, 0, 0L, 0, 4, "SEO Expert", null, null });
        }
    }
}
