using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignLeadGoalOwnerSubmissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ad_campaign_id",
                table: "property_submissions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meta_leadgen_id",
                table: "property_submissions",
                type: "varchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "lead_goal",
                table: "ad_campaign",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_ad_campaign_id",
                table: "property_submissions",
                column: "ad_campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_meta_leadgen_id",
                table: "property_submissions",
                column: "meta_leadgen_id",
                unique: true,
                filter: "[meta_leadgen_id] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_property_submissions_ad_campaign_ad_campaign_id",
                table: "property_submissions",
                column: "ad_campaign_id",
                principalTable: "ad_campaign",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_property_submissions_ad_campaign_ad_campaign_id",
                table: "property_submissions");

            migrationBuilder.DropIndex(
                name: "IX_property_submissions_ad_campaign_id",
                table: "property_submissions");

            migrationBuilder.DropIndex(
                name: "IX_property_submissions_meta_leadgen_id",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "ad_campaign_id",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "meta_leadgen_id",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "lead_goal",
                table: "ad_campaign");
        }
    }
}
