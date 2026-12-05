using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicListingIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_product_image_video_property_id_media_type",
                table: "product_image_video",
                columns: new[] { "property_id", "media_type" });

            migrationBuilder.CreateIndex(
                name: "IX_product_onboard_activity_status_product_id",
                table: "product_onboard_activity",
                columns: new[] { "status", "product_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_product_image_video_property_id_media_type", table: "product_image_video");
            migrationBuilder.DropIndex(name: "IX_product_onboard_activity_status_product_id", table: "product_onboard_activity");
        }
    }
}
