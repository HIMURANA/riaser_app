using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class addNewZone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "zones",
                columns: new[] { "Id", "area_id", "created_at", "created_by", "image_url", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 48, 1, 0L, 0, null, "Block I Extention", "ব্লক আই এক্সটেনশন", 17, null, null },
                    { 49, 1, 0L, 0, null, "Block N Extention", "ব্লক এন এক্সটেনশন", 18, null, null },
                    { 50, 1, 0L, 0, null, "Block P Extention", "ব্লক পি এক্সটেনশন", 19, null, null },
                    { 51, 2, 0L, 0, null, "Sector 17", "সেক্টর ১৭", 17, null, null },
                    { 52, 2, 0L, 0, null, "Sector 18", "সেক্টর ১৮", 18, null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 48);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 49);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 50);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 51);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 52);
        }
    }
}
