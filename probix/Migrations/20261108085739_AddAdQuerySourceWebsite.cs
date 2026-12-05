using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddAdQuerySourceWebsite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "property_inquiry_id",
                table: "ad_queries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "source",
                table: "ad_queries",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_property_inquiry_id",
                table: "ad_queries",
                column: "property_inquiry_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ad_queries_property_inquiry_id",
                table: "ad_queries");

            migrationBuilder.DropColumn(
                name: "property_inquiry_id",
                table: "ad_queries");

            migrationBuilder.DropColumn(
                name: "source",
                table: "ad_queries");
        }
    }
}
