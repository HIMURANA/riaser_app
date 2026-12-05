using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddBlogFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "excerpt_bn",
                table: "blog_posts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "excerpt_en",
                table: "blog_posts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "featured",
                table: "blog_posts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "published_at",
                table: "blog_posts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "reading_minutes",
                table: "blog_posts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "seo_title",
                table: "blog_posts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tags",
                table: "blog_posts",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "excerpt_bn",
                table: "blog_posts");

            migrationBuilder.DropColumn(
                name: "excerpt_en",
                table: "blog_posts");

            migrationBuilder.DropColumn(
                name: "featured",
                table: "blog_posts");

            migrationBuilder.DropColumn(
                name: "published_at",
                table: "blog_posts");

            migrationBuilder.DropColumn(
                name: "reading_minutes",
                table: "blog_posts");

            migrationBuilder.DropColumn(
                name: "seo_title",
                table: "blog_posts");

            migrationBuilder.DropColumn(
                name: "tags",
                table: "blog_posts");
        }
    }
}
