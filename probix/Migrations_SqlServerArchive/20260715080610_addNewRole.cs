using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class addNewRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "access_level", "department_id", "name" },
                values: new object[] { 0, 4, "SEO Expert" });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "access_level", "created_at", "created_by", "department_id", "name", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 16, 0, 0L, 0, 4, "Senior Creative Designer", null, null },
                    { 17, 0, 0L, 0, 4, "Visual Designer", null, null },
                    { 18, 0, 0L, 0, 4, "Content Writter", null, null },
                    { 21, 1, 0L, 0, 6, "HR Executive", null, null },
                    { 22, 0, 0L, 0, 6, "Admin", null, null },
                    { 23, 0, 0L, 0, 6, "Accounts", null, null },
                    { 24, 0, 0L, 0, 6, "Advocate", null, null },
                    { 25, 0, 0L, 0, 6, "Support Staff", null, null },
                    { 30, 0, 0L, 0, 5, "Software Developer", null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 30);

            migrationBuilder.UpdateData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "access_level", "department_id", "name" },
                values: new object[] { 1, 6, "HR Executive" });
        }
    }
}
