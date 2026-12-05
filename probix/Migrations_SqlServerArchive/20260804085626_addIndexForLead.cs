using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class addIndexForLead : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_product_onboard_activity_product_id' AND object_id = OBJECT_ID('product_onboard_activity'))
BEGIN
    DROP INDEX [IX_product_onboard_activity_product_id] ON [product_onboard_activity];
END");

            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_lead_activities_lead_id' AND object_id = OBJECT_ID('lead_activities'))
BEGIN
    DROP INDEX [IX_lead_activities_lead_id] ON [lead_activities];
END");

            migrationBuilder.DropColumn(
                name: "designation_bn",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "designation_en",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "name_bn",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "name_en",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "rating",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "review_bn",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "review_en",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "completed_projects",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "satisfied_clients",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "years_of_experience",
                table: "about_us");

            migrationBuilder.RenameColumn(
                name: "image_url",
                table: "customer_experiences",
                newName: "title_bn");

            migrationBuilder.RenameColumn(
                name: "video_url",
                table: "area_guide_details",
                newName: "second_video_url");

            migrationBuilder.RenameColumn(
                name: "title_en",
                table: "about_us",
                newName: "page_title_en");

            migrationBuilder.RenameColumn(
                name: "title_bn",
                table: "about_us",
                newName: "vision_image");

            migrationBuilder.RenameColumn(
                name: "image",
                table: "about_us",
                newName: "second_master_mind_image");

            migrationBuilder.RenameColumn(
                name: "description_en",
                table: "about_us",
                newName: "vision_en");

            migrationBuilder.RenameColumn(
                name: "description_bn",
                table: "about_us",
                newName: "vision_bn");

            migrationBuilder.AddColumn<int>(
                name: "interior_id",
                table: "what_we_provides",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "interior_id",
                table: "just_call_aways",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "slug",
                table: "interiors",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "interior_id",
                table: "interior_informations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "interior_id",
                table: "interior_galleries",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "interior_id",
                table: "interior_faqs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "slug",
                table: "guide_details",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_bn",
                table: "guide_details",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_en",
                table: "guide_details",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "homepage",
                table: "gallery_albums",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "thumbnail_image",
                table: "customer_experiences",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "title_en",
                table: "customer_experiences",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "video_url",
                table: "customer_experiences",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "button_url",
                table: "blog_banners",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description_bn",
                table: "blog_banners",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description_en",
                table: "blog_banners",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "serial_no",
                table: "blog_banners",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "video_url",
                table: "blog_banners",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "button_url",
                table: "banner_sections",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description_bn",
                table: "banner_sections",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description_en",
                table: "banner_sections",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "video_url",
                table: "banner_sections",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meta_description",
                table: "area_guide_lists",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "first_video_url",
                table: "area_guide_details",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meta_description",
                table: "area_guide_details",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "slug",
                table: "about_us_galleries",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data1_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data1_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data2_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data2_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data3_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data3_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data4_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data4_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_title1_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_title1_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_title2_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_title2_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_title3_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_title3_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_title4_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_title4_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gallery_title_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gallery_title_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_designation_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_designation_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_image",
                table: "about_us",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_name_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_name_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_text_bn",
                table: "about_us",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_text_en",
                table: "about_us",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_title_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "master_mind_title_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "mission_bn",
                table: "about_us",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "mission_en",
                table: "about_us",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "mission_image",
                table: "about_us",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "mission_title_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "mission_title_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "our_story_bn",
                table: "about_us",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "our_story_en",
                table: "about_us",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "our_story_image",
                table: "about_us",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "our_story_title_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "our_story_title_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "page_banner_image",
                table: "about_us",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "page_title_bn",
                table: "about_us",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "second_master_mind_designation_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "second_master_mind_designation_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "second_master_mind_name_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "second_master_mind_name_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "second_master_mind_text_bn",
                table: "about_us",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "second_master_mind_text_en",
                table: "about_us",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "second_master_mind_title_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "second_master_mind_title_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "video_link",
                table: "about_us",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "vision_title_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "vision_title_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "why_us_title_bn",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "why_us_title_en",
                table: "about_us",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_onboard_activity_product_id_created_at",
                table: "product_onboard_activity",
                columns: new[] { "product_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_purpose",
                table: "product_basic_info",
                column: "purpose");

            migrationBuilder.CreateIndex(
                name: "IX_lead_activities_lead_id_created_at",
                table: "lead_activities",
                columns: new[] { "lead_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_client_requirment_purpose",
                table: "client_requirment",
                column: "purpose");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_product_onboard_activity_product_id_created_at",
                table: "product_onboard_activity");

            migrationBuilder.DropIndex(
                name: "IX_product_basic_info_purpose",
                table: "product_basic_info");

            migrationBuilder.DropIndex(
                name: "IX_lead_activities_lead_id_created_at",
                table: "lead_activities");

            migrationBuilder.DropIndex(
                name: "IX_client_requirment_purpose",
                table: "client_requirment");

            migrationBuilder.DropColumn(
                name: "interior_id",
                table: "what_we_provides");

            migrationBuilder.DropColumn(
                name: "interior_id",
                table: "just_call_aways");

            migrationBuilder.DropColumn(
                name: "slug",
                table: "interiors");

            migrationBuilder.DropColumn(
                name: "interior_id",
                table: "interior_informations");

            migrationBuilder.DropColumn(
                name: "interior_id",
                table: "interior_galleries");

            migrationBuilder.DropColumn(
                name: "interior_id",
                table: "interior_faqs");

            migrationBuilder.DropColumn(
                name: "slug",
                table: "guide_details");

            migrationBuilder.DropColumn(
                name: "title_bn",
                table: "guide_details");

            migrationBuilder.DropColumn(
                name: "title_en",
                table: "guide_details");

            migrationBuilder.DropColumn(
                name: "homepage",
                table: "gallery_albums");

            migrationBuilder.DropColumn(
                name: "thumbnail_image",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "title_en",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "video_url",
                table: "customer_experiences");

            migrationBuilder.DropColumn(
                name: "button_url",
                table: "blog_banners");

            migrationBuilder.DropColumn(
                name: "description_bn",
                table: "blog_banners");

            migrationBuilder.DropColumn(
                name: "description_en",
                table: "blog_banners");

            migrationBuilder.DropColumn(
                name: "serial_no",
                table: "blog_banners");

            migrationBuilder.DropColumn(
                name: "video_url",
                table: "blog_banners");

            migrationBuilder.DropColumn(
                name: "button_url",
                table: "banner_sections");

            migrationBuilder.DropColumn(
                name: "description_bn",
                table: "banner_sections");

            migrationBuilder.DropColumn(
                name: "description_en",
                table: "banner_sections");

            migrationBuilder.DropColumn(
                name: "video_url",
                table: "banner_sections");

            migrationBuilder.DropColumn(
                name: "meta_description",
                table: "area_guide_lists");

            migrationBuilder.DropColumn(
                name: "first_video_url",
                table: "area_guide_details");

            migrationBuilder.DropColumn(
                name: "meta_description",
                table: "area_guide_details");

            migrationBuilder.DropColumn(
                name: "slug",
                table: "about_us_galleries");

            migrationBuilder.DropColumn(
                name: "data1_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data1_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data2_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data2_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data3_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data3_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data4_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data4_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data_title1_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data_title1_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data_title2_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data_title2_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data_title3_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data_title3_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data_title4_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "data_title4_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "gallery_title_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "gallery_title_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_designation_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_designation_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_image",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_name_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_name_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_text_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_text_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_title_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "master_mind_title_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "mission_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "mission_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "mission_image",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "mission_title_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "mission_title_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "our_story_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "our_story_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "our_story_image",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "our_story_title_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "our_story_title_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "page_banner_image",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "page_title_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "second_master_mind_designation_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "second_master_mind_designation_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "second_master_mind_name_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "second_master_mind_name_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "second_master_mind_text_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "second_master_mind_text_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "second_master_mind_title_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "second_master_mind_title_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "video_link",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "vision_title_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "vision_title_en",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "why_us_title_bn",
                table: "about_us");

            migrationBuilder.DropColumn(
                name: "why_us_title_en",
                table: "about_us");

            migrationBuilder.RenameColumn(
                name: "title_bn",
                table: "customer_experiences",
                newName: "image_url");

            migrationBuilder.RenameColumn(
                name: "second_video_url",
                table: "area_guide_details",
                newName: "video_url");

            migrationBuilder.RenameColumn(
                name: "vision_image",
                table: "about_us",
                newName: "title_bn");

            migrationBuilder.RenameColumn(
                name: "vision_en",
                table: "about_us",
                newName: "description_en");

            migrationBuilder.RenameColumn(
                name: "vision_bn",
                table: "about_us",
                newName: "description_bn");

            migrationBuilder.RenameColumn(
                name: "second_master_mind_image",
                table: "about_us",
                newName: "image");

            migrationBuilder.RenameColumn(
                name: "page_title_en",
                table: "about_us",
                newName: "title_en");

            migrationBuilder.AddColumn<string>(
                name: "designation_bn",
                table: "customer_experiences",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "designation_en",
                table: "customer_experiences",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "name_bn",
                table: "customer_experiences",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "name_en",
                table: "customer_experiences",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "rating",
                table: "customer_experiences",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "review_bn",
                table: "customer_experiences",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "review_en",
                table: "customer_experiences",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "completed_projects",
                table: "about_us",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "satisfied_clients",
                table: "about_us",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "years_of_experience",
                table: "about_us",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_product_onboard_activity_product_id' AND object_id = OBJECT_ID('product_onboard_activity'))
BEGIN
    CREATE INDEX [IX_product_onboard_activity_product_id] ON [product_onboard_activity] ([product_id]);
END");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_lead_activities_lead_id' AND object_id = OBJECT_ID('lead_activities'))
BEGIN
    CREATE INDEX [IX_lead_activities_lead_id] ON [lead_activities] ([lead_id]);
END");
        }
    }
}
