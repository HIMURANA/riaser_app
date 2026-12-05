using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class fixProductFeatureEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "airport_distance",
                table: "product_feature",
                type: "decimal(18,2)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldMaxLength: 50);

            migrationBuilder.InsertData(
                table: "areas",
                columns: new[] { "Id", "city_id", "content_key", "created_at", "created_by", "image_url", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[] { 4, 1, "area_banani", 0L, 0, "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e65e02c57.jpg", "Banani", "বনানী", 4, null, null });

            migrationBuilder.InsertData(
                table: "zones",
                columns: new[] { "Id", "area_id", "created_at", "created_by", "image_url", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 36, 4, 0L, 0, null, "Block A", "ব্লক এ", 1, null, null },
                    { 37, 4, 0L, 0, null, "Block B", "ব্লক বি", 2, null, null },
                    { 38, 4, 0L, 0, null, "Block C", "ব্লক সি", 3, null, null },
                    { 39, 4, 0L, 0, null, "Block D", "ব্লক ডি", 4, null, null },
                    { 40, 4, 0L, 0, null, "Block E", "ব্লক ই", 5, null, null },
                    { 41, 4, 0L, 0, null, "Block F", "ব্লক এফ", 6, null, null },
                    { 42, 4, 0L, 0, null, "Block G", "ব্লক জি", 7, null, null },
                    { 43, 4, 0L, 0, null, "Block H", "ব্লক এইচ", 8, null, null },
                    { 44, 4, 0L, 0, null, "Block I", "ব্লক আই", 9, null, null },
                    { 45, 4, 0L, 0, null, "Block J", "ব্লক জে", 10, null, null },
                    { 46, 4, 0L, 0, null, "Block K", "ব্লক কে", 11, null, null },
                    { 47, 4, 0L, 0, null, "Block L", "ব্লক এল", 12, null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "areas",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 36);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 37);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 38);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 39);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 40);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 41);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 42);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 43);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 44);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 45);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 46);

            migrationBuilder.DeleteData(
                table: "zones",
                keyColumn: "Id",
                keyValue: 47);

            migrationBuilder.AlterColumn<int>(
                name: "airport_distance",
                table: "product_feature",
                type: "int",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldMaxLength: 50);
        }
    }
}
