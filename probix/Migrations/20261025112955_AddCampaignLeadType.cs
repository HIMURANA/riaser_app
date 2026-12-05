using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignLeadType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "query_area_id",
                table: "ad_campaign",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "query_property_type_id",
                table: "ad_campaign",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "query_purpose",
                table: "ad_campaign",
                type: "int",
                nullable: true);


        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {


            migrationBuilder.DropColumn(
                name: "query_area_id",
                table: "ad_campaign");

            migrationBuilder.DropColumn(
                name: "query_property_type_id",
                table: "ad_campaign");

            migrationBuilder.DropColumn(
                name: "query_purpose",
                table: "ad_campaign");
        }
    }
}
