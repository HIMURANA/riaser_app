using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "about_us",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    page_title_en = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    page_title_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    page_banner_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    our_story_title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    our_story_title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    our_story_en = table.Column<string>(type: "citext", nullable: true),
                    our_story_bn = table.Column<string>(type: "citext", nullable: true),
                    our_story_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    mission_title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    mission_title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    mission_en = table.Column<string>(type: "citext", nullable: true),
                    mission_bn = table.Column<string>(type: "citext", nullable: true),
                    mission_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    vision_title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    vision_title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    vision_en = table.Column<string>(type: "citext", nullable: true),
                    vision_bn = table.Column<string>(type: "citext", nullable: true),
                    vision_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    video_link = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    why_us_title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    why_us_title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    gallery_title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    gallery_title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data_title1_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data_title1_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data1_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data1_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data_title2_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data_title2_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data2_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data2_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data_title3_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data_title3_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data3_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data3_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data_title4_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data_title4_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data4_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    data4_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    master_mind_title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    master_mind_title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    master_mind_name_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    master_mind_name_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    master_mind_designation_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    master_mind_designation_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    master_mind_text_en = table.Column<string>(type: "citext", nullable: true),
                    master_mind_text_bn = table.Column<string>(type: "citext", nullable: true),
                    master_mind_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    second_master_mind_title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    second_master_mind_title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    second_master_mind_name_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    second_master_mind_name_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    second_master_mind_designation_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    second_master_mind_designation_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    second_master_mind_text_en = table.Column<string>(type: "citext", nullable: true),
                    second_master_mind_text_bn = table.Column<string>(type: "citext", nullable: true),
                    second_master_mind_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_about_us", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "about_us_galleries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    album_id = table.Column<int>(type: "integer", nullable: false),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    image_url = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_about_us_galleries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "add_property_forms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    property_type = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    purpose = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    city = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    area = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    address = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    price = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    description = table.Column<string>(type: "citext", nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_add_property_forms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "area_guide_details",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    area_id = table.Column<int>(type: "integer", nullable: false),
                    option_id = table.Column<int>(type: "integer", nullable: false),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    first_video_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    second_video_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    meta_description = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_area_guide_details", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "area_guide_lists",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    thumbnail = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    banner = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    meta_description = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    tagline_en = table.Column<string>(type: "citext", maxLength: 400, nullable: true),
                    tagline_bn = table.Column<string>(type: "citext", maxLength: 400, nullable: true),
                    listing_area_id = table.Column<int>(type: "integer", nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_area_guide_lists", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "area_guide_options",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    area_list_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_area_guide_options", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "area_highlights",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    area_id = table.Column<int>(type: "integer", nullable: false),
                    name_en = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    name_bn = table.Column<string>(type: "citext", maxLength: 150, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 150, nullable: true),
                    tagline_en = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    tagline_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    is_featured = table.Column<bool>(type: "boolean", nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_area_highlights", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "areas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    content_key = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    image_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    city_id = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_areas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "banner_sections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    subtitle_en = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    subtitle_bn = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    banner_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    video_url = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    button_url = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    banner_type = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_banner_sections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "blog_banners",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    banner_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    video_url = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    button_url = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blog_banners", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "blog_categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blog_categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "blog_comments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    blog_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    comment = table.Column<string>(type: "citext", nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blog_comments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "blog_posts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    content_en = table.Column<string>(type: "citext", nullable: true),
                    content_bn = table.Column<string>(type: "citext", nullable: true),
                    category_id = table.Column<int>(type: "integer", nullable: false),
                    author_name = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    image_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    meta_description = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    views = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    excerpt_en = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    excerpt_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    tags = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    featured = table.Column<bool>(type: "boolean", nullable: false),
                    reading_minutes = table.Column<int>(type: "integer", nullable: true),
                    published_at = table.Column<long>(type: "bigint", nullable: true),
                    seo_title = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blog_posts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "branches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    address = table.Column<string>(type: "citext", maxLength: 1000, nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "career_pages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    banner_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_career_pages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "cities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    content_key = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    image_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    district_id = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "client_information",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    full_name = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    address = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    office_address = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    gender = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    occupation = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    company_name = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    designation = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    govt_id = table.Column<string>(type: "citext", nullable: true),
                    passport_no = table.Column<string>(type: "citext", nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    phone = table.Column<string>(type: "citext", nullable: false),
                    alternative_phone = table.Column<string>(type: "citext", nullable: true),
                    overseas_country = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    date_of_birth = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client_information", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "contact_forms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    subject = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    message = table.Column<string>(type: "citext", nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contact_forms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "contact_pages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    address_en = table.Column<string>(type: "citext", nullable: true),
                    address_bn = table.Column<string>(type: "citext", nullable: true),
                    phone = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    map_url = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contact_pages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "conversation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    is_group = table.Column<bool>(type: "boolean", nullable: false),
                    name = table.Column<string>(type: "citext", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "customer_experiences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    video_url = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    thumbnail_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_experiences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "cv_banks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    cv_file_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    cover_letter = table.Column<string>(type: "citext", nullable: true),
                    applied_position = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cv_banks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "demo_requests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    company = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    token_hash = table.Column<string>(type: "citext", maxLength: 64, nullable: true),
                    approved_by = table.Column<int>(type: "integer", nullable: true),
                    approved_at = table.Column<long>(type: "bigint", nullable: true),
                    expires_at = table.Column<long>(type: "bigint", nullable: true),
                    last_access_at = table.Column<long>(type: "bigint", nullable: true),
                    access_count = table.Column<int>(type: "integer", nullable: false),
                    admin_note = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_demo_requests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "departments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "developer_company",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    name_bn = table.Column<string>(type: "citext", nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_developer_company", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "device_punch_log",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    device_serial = table.Column<string>(type: "citext", maxLength: 64, nullable: false),
                    enroll_number = table.Column<string>(type: "citext", maxLength: 64, nullable: false),
                    punch_time = table.Column<long>(type: "bigint", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device_punch_log", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "email_intake_log",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    message_id = table.Column<string>(type: "citext", maxLength: 300, nullable: false),
                    from_email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    subject = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    outcome = table.Column<int>(type: "integer", nullable: false),
                    detail = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    candidate_id = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_email_intake_log", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "faqs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    question_en = table.Column<string>(type: "citext", maxLength: 1000, nullable: false),
                    question_bn = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    answer_en = table.Column<string>(type: "citext", nullable: true),
                    answer_bn = table.Column<string>(type: "citext", nullable: true),
                    faq_type = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    pages = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_faqs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "gallery_albums",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    homepage = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gallery_albums", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "guide_details",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    guide_id = table.Column<int>(type: "integer", nullable: false),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    video_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_guide_details", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "guide_lists",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    thumbnail = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    banner = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    intro_en = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    intro_bn = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_guide_lists", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "hero_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    page_key = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    mode = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    video_path = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    poster_path = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    slide_interval_seconds = table.Column<int>(type: "integer", nullable: false),
                    eyebrow_en = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    eyebrow_bn = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    title_en = table.Column<string>(type: "citext", maxLength: 300, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: false),
                    subtitle_en = table.Column<string>(type: "citext", maxLength: 600, nullable: false),
                    subtitle_bn = table.Column<string>(type: "citext", maxLength: 600, nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hero_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "hero_slides",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    page_key = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    image_path = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    alt_en = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    alt_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hero_slides", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "holidays",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    date = table.Column<long>(type: "bigint", nullable: false),
                    is_recurring_yearly = table.Column<bool>(type: "boolean", nullable: false),
                    holiday_type = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_holidays", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "how_it_works",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    icon_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_how_it_works", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "iclock_request_log",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    endpoint = table.Column<string>(type: "citext", maxLength: 64, nullable: false),
                    method = table.Column<string>(type: "citext", maxLength: 8, nullable: false),
                    query_string = table.Column<string>(type: "citext", nullable: true),
                    remote_ip = table.Column<string>(type: "citext", maxLength: 64, nullable: true),
                    body_preview = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_iclock_request_log", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "interior_faqs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    interior_id = table.Column<int>(type: "integer", nullable: false),
                    question_en = table.Column<string>(type: "citext", maxLength: 1000, nullable: false),
                    question_bn = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    answer_en = table.Column<string>(type: "citext", nullable: true),
                    answer_bn = table.Column<string>(type: "citext", nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interior_faqs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "interior_galleries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    interior_id = table.Column<int>(type: "integer", nullable: false),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    image_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interior_galleries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "interior_informations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    interior_id = table.Column<int>(type: "integer", nullable: false),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interior_informations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "interiors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    subtitle_en = table.Column<string>(type: "citext", nullable: true),
                    subtitle_bn = table.Column<string>(type: "citext", nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    banner_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interiors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "job_cvs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    job_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    cv_file_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    cover_letter = table.Column<string>(type: "citext", nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_cvs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "jobs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    location = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    department = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    job_type = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    vacancy = table.Column<int>(type: "integer", nullable: false),
                    deadline = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    requirements_en = table.Column<string>(type: "citext", nullable: true),
                    requirements_bn = table.Column<string>(type: "citext", nullable: true),
                    salary_range = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "just_call_aways",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    interior_id = table.Column<int>(type: "integer", nullable: false),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    phone_no = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_just_call_aways", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "land_profit_bonus_tier",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    min_profit = table.Column<decimal>(type: "numeric", nullable: false),
                    max_profit = table.Column<decimal>(type: "numeric", nullable: true),
                    bonus_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    description = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_land_profit_bonus_tier", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "lead_source",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_source", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "leave_type",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    is_partial_day_request_allowed = table.Column<bool>(type: "boolean", nullable: false),
                    max_days_allowed = table.Column<int>(type: "integer", nullable: true),
                    is_leave_in_advance_days_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    leave_in_advance_days = table.Column<int>(type: "integer", nullable: true),
                    auto_assign_new_employee_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    isUnpaid = table.Column<bool>(type: "boolean", nullable: false),
                    isRoaster = table.Column<bool>(type: "boolean", nullable: false),
                    description = table.Column<string>(type: "citext", nullable: true),
                    is_past_date_leave_allowed = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave_type", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "loan_applies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    bank_id = table.Column<int>(type: "integer", nullable: false),
                    loan_amount = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    monthly_income = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    profession = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    city = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_applies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "loan_banks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    bank_name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    logo = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    interest_rate = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    max_loan_amount = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    max_tenure = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    processing_fee = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    rate_min = table.Column<decimal>(type: "numeric(6,2)", nullable: true),
                    rate_max = table.Column<decimal>(type: "numeric(6,2)", nullable: true),
                    max_ltv_percent = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    tenure_years = table.Column<int>(type: "integer", nullable: true),
                    rates_updated_at = table.Column<long>(type: "bigint", nullable: true),
                    source = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    website_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_banks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "loan_benefits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    icon = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_benefits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "loan_instructions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_instructions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "measurement_units",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    short_name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    name_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    short_name_bn = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    for_Land = table.Column<bool>(type: "boolean", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_measurement_units", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "menu_group",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    icon = table.Column<string>(type: "citext", nullable: true),
                    content_key = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menu_group", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "nav_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    location = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    parent_id = table.Column<int>(type: "integer", nullable: true),
                    label_en = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    label_bn = table.Column<string>(type: "citext", maxLength: 150, nullable: true),
                    description_en = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    description_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    href = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    icon = table.Column<string>(type: "citext", maxLength: 40, nullable: true),
                    new_tab = table.Column<bool>(type: "boolean", nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nav_items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "notices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    content = table.Column<string>(type: "citext", nullable: false),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    active_from = table.Column<long>(type: "bigint", nullable: true),
                    active_to = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    is_pinned = table.Column<bool>(type: "boolean", nullable: false),
                    attachment_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    attachment_name = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    attachment_type = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    view_count = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "notification",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "citext", nullable: false),
                    message = table.Column<string>(type: "citext", nullable: false),
                    link = table.Column<string>(type: "citext", nullable: true),
                    related_id = table.Column<int>(type: "integer", nullable: true),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    read_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "our_teams",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    designation_en = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    designation_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    department = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    image_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    facebook_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    linkedin_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_our_teams", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "page_meta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    page_key = table.Column<string>(type: "citext", maxLength: 40, nullable: false),
                    seo_title_en = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    seo_title_bn = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    seo_description_en = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    seo_description_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    og_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    eyebrow_en = table.Column<string>(type: "citext", maxLength: 150, nullable: true),
                    eyebrow_bn = table.Column<string>(type: "citext", maxLength: 150, nullable: true),
                    title_en = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    title_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    subtitle_en = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    subtitle_bn = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    intro_en = table.Column<string>(type: "citext", nullable: true),
                    intro_bn = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_page_meta", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "partners",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    logo = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    website_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_partners", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pay_head_type",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    category = table.Column<int>(type: "integer", nullable: false),
                    calculation_type = table.Column<int>(type: "integer", nullable: false),
                    default_percentage = table.Column<decimal>(type: "numeric", nullable: true),
                    is_system_reserved = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pay_head_type", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "privacy_policies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    policy_en = table.Column<string>(type: "citext", nullable: true),
                    policy_bn = table.Column<string>(type: "citext", nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_privacy_policies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "product_image_video",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<int>(type: "integer", nullable: false),
                    media_type = table.Column<int>(type: "integer", nullable: false),
                    url = table.Column<string>(type: "citext", nullable: false),
                    sort = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_image_video", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "project_inquiries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<int>(type: "integer", nullable: false),
                    project_title = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    name = table.Column<string>(type: "citext", maxLength: 120, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    message = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    inquiry_status = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_inquiries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "projects",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    slug = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    title_en = table.Column<string>(type: "citext", maxLength: 300, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    tagline_en = table.Column<string>(type: "citext", maxLength: 400, nullable: true),
                    tagline_bn = table.Column<string>(type: "citext", maxLength: 400, nullable: true),
                    summary_en = table.Column<string>(type: "citext", nullable: true),
                    summary_bn = table.Column<string>(type: "citext", nullable: true),
                    project_status = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    location_en = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    location_bn = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    address_en = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    address_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    map_url = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    hero_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    hero_video = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    theme_color = table.Column<string>(type: "citext", maxLength: 20, nullable: true),
                    land_size = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    apartment_size = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    building_size = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    bedrooms = table.Column<int>(type: "integer", nullable: true),
                    bathrooms = table.Column<int>(type: "integer", nullable: true),
                    balconies = table.Column<int>(type: "integer", nullable: true),
                    has_parking = table.Column<bool>(type: "boolean", nullable: false),
                    handover_en = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    handover_bn = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    starting_price = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    price_note_en = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    price_note_bn = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    brochure_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    contact_phone = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    contact_whatsapp = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    specs_json = table.Column<string>(type: "citext", nullable: true),
                    distances_json = table.Column<string>(type: "citext", nullable: true),
                    floor_plans_json = table.Column<string>(type: "citext", nullable: true),
                    gallery_json = table.Column<string>(type: "citext", nullable: true),
                    highlights_json = table.Column<string>(type: "citext", nullable: true),
                    meta_description = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    is_featured = table.Column<bool>(type: "boolean", nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_projects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "property_ads",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    ad_type = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    position = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    image_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    link_url = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_ads", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "property_ads_products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ad_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_ads_products", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "property_inquiries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    property_id = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    property_title = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "citext", maxLength: 120, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    message = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    preferred_time = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    contacted_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_inquiries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "property_tags",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<string>(type: "citext", maxLength: 40, nullable: false),
                    tag = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    ends_at = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_tags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "property_type",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    property_category = table.Column<int>(type: "integer", nullable: false),
                    is_land = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_type", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "recipient_group_clients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    group_id = table.Column<int>(type: "integer", nullable: false),
                    client_name = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    phone_no = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipient_group_clients", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "request_property_forms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    property_type = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    purpose = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    city = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    area = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    budget = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    description = table.Column<string>(type: "citext", nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_request_property_forms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sales_count_tier",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    participant_type = table.Column<int>(type: "integer", nullable: false),
                    purpose = table.Column<int>(type: "integer", nullable: true),
                    min_ordinal = table.Column<int>(type: "integer", nullable: false),
                    max_ordinal = table.Column<int>(type: "integer", nullable: true),
                    percentage = table.Column<decimal>(type: "numeric", nullable: false),
                    flat_bonus_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    description = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_count_tier", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "service_requests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kind = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "citext", maxLength: 120, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    preferred_time = table.Column<string>(type: "citext", maxLength: 60, nullable: true),
                    message = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    property_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    property_title = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    bank_id = table.Column<int>(type: "integer", nullable: true),
                    bank_name = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    loan_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    monthly_income = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    profession = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    interior_slug = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    interior_title = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    space_type = table.Column<string>(type: "citext", maxLength: 60, nullable: true),
                    location = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    size_sqft = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    budget = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    lead_status = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    source = table.Column<string>(type: "citext", maxLength: 40, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_requests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "site_blocks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    page_key = table.Column<string>(type: "citext", maxLength: 40, nullable: false),
                    section_key = table.Column<string>(type: "citext", maxLength: 60, nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    title_en = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    title_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    subtitle_en = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    subtitle_bn = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    body_en = table.Column<string>(type: "citext", nullable: true),
                    body_bn = table.Column<string>(type: "citext", nullable: true),
                    icon = table.Column<string>(type: "citext", maxLength: 60, nullable: true),
                    image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    link_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    cta_en = table.Column<string>(type: "citext", maxLength: 120, nullable: true),
                    cta_bn = table.Column<string>(type: "citext", maxLength: 120, nullable: true),
                    value = table.Column<string>(type: "citext", maxLength: 60, nullable: true),
                    extra_json = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_blocks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "site_sections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    page_key = table.Column<string>(type: "citext", maxLength: 40, nullable: false),
                    section_key = table.Column<string>(type: "citext", maxLength: 60, nullable: false),
                    enabled = table.Column<bool>(type: "boolean", nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    eyebrow_en = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    eyebrow_bn = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    title_en = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    title_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    subtitle_en = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    subtitle_bn = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    cta_label_en = table.Column<string>(type: "citext", maxLength: 120, nullable: true),
                    cta_label_bn = table.Column<string>(type: "citext", maxLength: 120, nullable: true),
                    cta_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_sections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "site_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_name_en = table.Column<string>(type: "citext", maxLength: 150, nullable: true),
                    company_name_bn = table.Column<string>(type: "citext", maxLength: 150, nullable: true),
                    footer_about_en = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    footer_about_bn = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    footer_tagline_en = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    footer_tagline_bn = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    address_en = table.Column<string>(type: "citext", nullable: true),
                    address_bn = table.Column<string>(type: "citext", nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    advisor_phone = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    whatsapp_number = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    map_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    logo = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    default_og_image = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    phones_json = table.Column<string>(type: "citext", nullable: true),
                    socials_json = table.Column<string>(type: "citext", nullable: true),
                    hours_json = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sms_campaigns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    message = table.Column<string>(type: "citext", nullable: false),
                    send_type = table.Column<int>(type: "integer", nullable: false),
                    group_id = table.Column<int>(type: "integer", nullable: true),
                    recipients = table.Column<string>(type: "citext", nullable: true),
                    is_executed = table.Column<bool>(type: "boolean", nullable: false),
                    scheduled_time = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sms_campaigns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sms_histories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    recipients = table.Column<string>(type: "citext", nullable: false),
                    message = table.Column<string>(type: "citext", nullable: false),
                    send_type = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sms_histories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sms_recipient_groups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    description = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sms_recipient_groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "testimonials",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    role_en = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    role_bn = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    avatar = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    quote_en = table.Column<string>(type: "citext", nullable: true),
                    quote_bn = table.Column<string>(type: "citext", nullable: true),
                    rating = table.Column<int>(type: "integer", nullable: false),
                    source = table.Column<string>(type: "citext", maxLength: 40, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_testimonials", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "text_overrides",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    @namespace = table.Column<string>(name: "namespace", type: "citext", maxLength: 60, nullable: false),
                    text_key = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    value_en = table.Column<string>(type: "citext", nullable: true),
                    value_bn = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_text_overrides", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "time_clock_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    office_start_time = table.Column<long>(type: "bigint", nullable: true),
                    office_end_time = table.Column<long>(type: "bigint", nullable: true),
                    off_day = table.Column<int[]>(type: "integer[]", nullable: true),
                    late_grace_time = table.Column<int>(type: "integer", nullable: true),
                    early_exit_grace_time = table.Column<int>(type: "integer", nullable: true),
                    device_ips = table.Column<string[]>(type: "text[]", nullable: true),
                    lead_follow_up_hours = table.Column<double>(type: "double precision", nullable: true),
                    query_follow_up_hours = table.Column<double>(type: "double precision", nullable: true),
                    danger_rate_threshold = table.Column<int>(type: "integer", nullable: true),
                    danger_late_count = table.Column<int>(type: "integer", nullable: true),
                    danger_absent_days = table.Column<int>(type: "integer", nullable: true),
                    warning_rate_threshold = table.Column<int>(type: "integer", nullable: true),
                    warning_late_count = table.Column<int>(type: "integer", nullable: true),
                    warning_absent_days = table.Column<int>(type: "integer", nullable: true),
                    very_good_rate_threshold = table.Column<int>(type: "integer", nullable: true),
                    very_good_late_count = table.Column<int>(type: "integer", nullable: true),
                    warning_leave_days = table.Column<int>(type: "integer", nullable: true),
                    danger_leave_days = table.Column<int>(type: "integer", nullable: true),
                    late_count_per_deduction_day = table.Column<int>(type: "integer", nullable: true),
                    late_exit_grace_time = table.Column<int>(type: "integer", nullable: true),
                    roster_half_day_min_hours = table.Column<decimal>(type: "numeric(4,2)", nullable: true),
                    roster_full_day_min_hours = table.Column<decimal>(type: "numeric(4,2)", nullable: true),
                    roster_monthly_limit = table.Column<bool>(type: "boolean", nullable: true),
                    roster_carry_last_week = table.Column<bool>(type: "boolean", nullable: true),
                    roster_carry_days = table.Column<int>(type: "integer", nullable: true),
                    allow_edit_off_day_attendance = table.Column<bool>(type: "boolean", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_clock_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "user_otp",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    phone = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    otp = table.Column<int>(type: "integer", nullable: false),
                    expiry_time = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_otp", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "what_we_provides",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    interior_id = table.Column<int>(type: "integer", nullable: false),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    icon = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_what_we_provides", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "whatsapp_conversation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    wa_id = table.Column<string>(type: "citext", maxLength: 32, nullable: false),
                    profile_name = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    last_message_at = table.Column<long>(type: "bigint", nullable: false),
                    last_inbound_at = table.Column<long>(type: "bigint", nullable: true),
                    last_message_preview = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    unread_count = table.Column<int>(type: "integer", nullable: false),
                    bot_paused_until = table.Column<long>(type: "bigint", nullable: true),
                    channel = table.Column<int>(type: "integer", nullable: false),
                    visitor_token_hash = table.Column<string>(type: "citext", maxLength: 64, nullable: true),
                    visitor_phone = table.Column<string>(type: "citext", maxLength: 32, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_conversation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "whatsapp_report_settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_name = table.Column<string>(type: "citext", nullable: true),
                    company_logo_url = table.Column<string>(type: "citext", nullable: true),
                    md_whatsapp_number = table.Column<string>(type: "citext", nullable: true),
                    chairman_whatsapp_number = table.Column<string>(type: "citext", nullable: true),
                    additional_numbers = table.Column<string>(type: "citext", nullable: true),
                    report_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    report_time_hour = table.Column<int>(type: "integer", nullable: false),
                    mgmt_daily_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    mgmt_weekly_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    mgmt_monthly_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    mgmt_report_hour = table.Column<int>(type: "integer", nullable: false),
                    mgmt_weekly_day = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_report_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "why_us",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title_en = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    title_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    description_en = table.Column<string>(type: "citext", nullable: true),
                    description_bn = table.Column<string>(type: "citext", nullable: true),
                    icon = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_why_us", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "zones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    name_bn = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    image_url = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    area_id = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "monthly_target",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    purpose = table.Column<int>(type: "integer", nullable: false),
                    branch_id = table.Column<int>(type: "integer", nullable: true),
                    target_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    effective_from = table.Column<long>(type: "bigint", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_monthly_target", x => x.Id);
                    table.ForeignKey(
                        name: "FK_monthly_target_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    employee_id = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    img_url = table.Column<string>(type: "citext", nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    password = table.Column<string>(type: "citext", nullable: true),
                    is_super = table.Column<bool>(type: "boolean", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: true),
                    last_working_date = table.Column<long>(type: "bigint", nullable: true),
                    dob = table.Column<long>(type: "bigint", nullable: true),
                    joining_date = table.Column<long>(type: "bigint", nullable: true),
                    alternative_phone = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    address = table.Column<string>(type: "citext", nullable: true),
                    is_profile_verified = table.Column<bool>(type: "boolean", nullable: false),
                    profile_verified_by = table.Column<int>(type: "integer", nullable: true),
                    profile_verified_at = table.Column<long>(type: "bigint", nullable: true),
                    ConversationId = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_users_conversation_ConversationId",
                        column: x => x.ConversationId,
                        principalTable: "conversation",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "job_circulars",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    title = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    slug = table.Column<string>(type: "citext", maxLength: 300, nullable: false),
                    department_id = table.Column<int>(type: "integer", nullable: true),
                    branch_id = table.Column<int>(type: "integer", nullable: true),
                    location = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    employment_type = table.Column<int>(type: "integer", nullable: false),
                    vacancy = table.Column<int>(type: "integer", nullable: false),
                    experience_min = table.Column<int>(type: "integer", nullable: true),
                    experience_max = table.Column<int>(type: "integer", nullable: true),
                    salary_min = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    salary_max = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    is_salary_negotiable = table.Column<bool>(type: "boolean", nullable: false),
                    education = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    skills = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    description = table.Column<string>(type: "citext", nullable: true),
                    responsibilities = table.Column<string>(type: "citext", nullable: true),
                    requirements = table.Column<string>(type: "citext", nullable: true),
                    benefits = table.Column<string>(type: "citext", nullable: true),
                    deadline = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    published_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_circulars", x => x.Id);
                    table.ForeignKey(
                        name: "FK_job_circulars_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_job_circulars_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "payroll_run",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    month = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    branch_id = table.Column<int>(type: "integer", nullable: true),
                    department_id = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    generated_at = table.Column<long>(type: "bigint", nullable: false),
                    finalized_at = table.Column<long>(type: "bigint", nullable: true),
                    finalized_by = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_run", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payroll_run_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_payroll_run_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    access_level = table.Column<int>(type: "integer", nullable: false),
                    department_id = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_roles_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "menus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    serial_no = table.Column<int>(type: "integer", nullable: false),
                    icon = table.Column<string>(type: "citext", nullable: true),
                    content_key = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    is_menu = table.Column<bool>(type: "boolean", nullable: false),
                    route = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    is_parent = table.Column<bool>(type: "boolean", nullable: false),
                    parent_id = table.Column<int>(type: "integer", nullable: false),
                    group_id = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_menus_menu_group_group_id",
                        column: x => x.group_id,
                        principalTable: "menu_group",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "client_requirment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    purpose = table.Column<int>(type: "integer", nullable: false),
                    product_type = table.Column<int>(type: "integer", nullable: false),
                    property_type_id = table.Column<int>(type: "integer", nullable: false),
                    city_id = table.Column<int>(type: "integer", nullable: false),
                    area_id = table.Column<int>(type: "integer", nullable: false),
                    zone = table.Column<string>(type: "citext", nullable: false),
                    min_size = table.Column<string>(type: "citext", nullable: true),
                    max_size = table.Column<string>(type: "citext", nullable: true),
                    measurement_unit_id = table.Column<int>(type: "integer", nullable: true),
                    facing = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    min_budget = table.Column<string>(type: "citext", nullable: true),
                    max_budget = table.Column<string>(type: "citext", nullable: true),
                    bed_room = table.Column<string>(type: "citext", nullable: true),
                    bath_room = table.Column<string>(type: "citext", nullable: true),
                    balcony = table.Column<string>(type: "citext", nullable: true),
                    parking = table.Column<string>(type: "citext", nullable: true),
                    servant_room = table.Column<bool>(type: "boolean", nullable: true),
                    servant_bath = table.Column<bool>(type: "boolean", nullable: true),
                    titas_gas = table.Column<bool>(type: "boolean", nullable: true),
                    construction_status = table.Column<int>(type: "integer", nullable: true),
                    is_bachelor = table.Column<bool>(type: "boolean", nullable: true),
                    family_member = table.Column<string>(type: "citext", nullable: true),
                    time_of_rent = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client_requirment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_client_requirment_areas_area_id",
                        column: x => x.area_id,
                        principalTable: "areas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_client_requirment_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_client_requirment_measurement_units_measurement_unit_id",
                        column: x => x.measurement_unit_id,
                        principalTable: "measurement_units",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_client_requirment_property_type_property_type_id",
                        column: x => x.property_type_id,
                        principalTable: "property_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "whatsapp_message",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    conversation_id = table.Column<int>(type: "integer", nullable: false),
                    wa_message_id = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    direction = table.Column<int>(type: "integer", nullable: false),
                    sender = table.Column<int>(type: "integer", nullable: false),
                    body = table.Column<string>(type: "citext", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    error_text = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    payload = table.Column<string>(type: "citext", nullable: true),
                    staff_user_id = table.Column<int>(type: "integer", nullable: true),
                    sent_at = table.Column<long>(type: "bigint", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_message", x => x.Id);
                    table.ForeignKey(
                        name: "FK_whatsapp_message_whatsapp_conversation_conversation_id",
                        column: x => x.conversation_id,
                        principalTable: "whatsapp_conversation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "education",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    level = table.Column<int>(type: "integer", nullable: false),
                    board = table.Column<int>(type: "integer", nullable: true),
                    major_or_group = table.Column<string>(type: "citext", nullable: true),
                    institute_name = table.Column<string>(type: "citext", nullable: true),
                    year_of_passing = table.Column<int>(type: "integer", nullable: true),
                    result = table.Column<string>(type: "citext", nullable: true),
                    certificate_attachment = table.Column<string>(type: "citext", nullable: true),
                    additional_achievement = table.Column<string>(type: "citext", nullable: true),
                    additional_achievement_attachment = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_education", x => x.Id);
                    table.ForeignKey(
                        name: "FK_education_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_experience",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    company_name = table.Column<string>(type: "citext", nullable: true),
                    company_address = table.Column<string>(type: "citext", nullable: true),
                    company_phone = table.Column<string>(type: "citext", nullable: true),
                    designation = table.Column<string>(type: "citext", nullable: true),
                    joining_date = table.Column<long>(type: "bigint", nullable: true),
                    retirement_date = table.Column<long>(type: "bigint", nullable: true),
                    is_verified = table.Column<bool>(type: "boolean", nullable: false),
                    verified_by = table.Column<int>(type: "integer", nullable: true),
                    verified_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_experience", x => x.Id);
                    table.ForeignKey(
                        name: "FK_job_experience_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "leave",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    leave_type_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    is_approved = table.Column<bool>(type: "boolean", nullable: false),
                    is_review_requested = table.Column<bool>(type: "boolean", nullable: false),
                    is_review_accepted = table.Column<bool>(type: "boolean", nullable: false),
                    is_review_rejected = table.Column<bool>(type: "boolean", nullable: false),
                    review_responded_by = table.Column<int>(type: "integer", nullable: true),
                    review_responded_at = table.Column<long>(type: "bigint", nullable: true),
                    review_note = table.Column<string>(type: "citext", nullable: true),
                    approved_by = table.Column<int>(type: "integer", nullable: true),
                    approved_at = table.Column<long>(type: "bigint", nullable: true),
                    approved_note = table.Column<string>(type: "citext", nullable: true),
                    is_rejected = table.Column<bool>(type: "boolean", nullable: false),
                    rejected_by = table.Column<int>(type: "integer", nullable: true),
                    rejected_at = table.Column<long>(type: "bigint", nullable: true),
                    rejected_note = table.Column<string>(type: "citext", nullable: true),
                    is_partial_day = table.Column<bool>(type: "boolean", nullable: false),
                    partial_day_period = table.Column<int>(type: "integer", nullable: true),
                    start_date = table.Column<long>(type: "bigint", nullable: true),
                    end_date = table.Column<long>(type: "bigint", nullable: true),
                    total_leave_duration_days = table.Column<decimal>(type: "numeric", nullable: true),
                    assign_to = table.Column<int>(type: "integer", nullable: true),
                    roasterDate = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "citext", nullable: false),
                    attachment_url = table.Column<string>(type: "citext", nullable: true),
                    attachment_name = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave", x => x.Id);
                    table.ForeignKey(
                        name: "FK_leave_leave_type_leave_type_id",
                        column: x => x.leave_type_id,
                        principalTable: "leave_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leave_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "leave_balance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    leave_type_id = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    allocated_leave_days = table.Column<decimal>(type: "numeric", nullable: false),
                    remaining_leave_days = table.Column<decimal>(type: "numeric", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave_balance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_leave_balance_leave_type_leave_type_id",
                        column: x => x.leave_type_id,
                        principalTable: "leave_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leave_balance_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "manual_punch_request",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    request_type = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    request_time = table.Column<long>(type: "bigint", nullable: false),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", nullable: true),
                    ip_address = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    note = table.Column<string>(type: "citext", nullable: true),
                    approved_by = table.Column<int>(type: "integer", nullable: true),
                    approved_at = table.Column<long>(type: "bigint", nullable: true),
                    rejected_by = table.Column<int>(type: "integer", nullable: true),
                    rejected_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_manual_punch_request", x => x.Id);
                    table.ForeignKey(
                        name: "FK_manual_punch_request_users_approved_by",
                        column: x => x.approved_by,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_manual_punch_request_users_rejected_by",
                        column: x => x.rejected_by,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_manual_punch_request_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "media_work_items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "citext", maxLength: 2000, nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    start_at = table.Column<long>(type: "bigint", nullable: false),
                    end_at = table.Column<long>(type: "bigint", nullable: true),
                    assignee_id = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    completed_at = table.Column<long>(type: "bigint", nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: true),
                    product_id = table.Column<int>(type: "integer", nullable: true),
                    output_link = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    done_note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_work_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_work_items_users_assignee_id",
                        column: x => x.assignee_id,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "message",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    conversation_id = table.Column<int>(type: "integer", nullable: false),
                    sender_id = table.Column<int>(type: "integer", nullable: false),
                    content = table.Column<string>(type: "citext", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_message", x => x.Id);
                    table.ForeignKey(
                        name: "FK_message_conversation_conversation_id",
                        column: x => x.conversation_id,
                        principalTable: "conversation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_message_users_sender_id",
                        column: x => x.sender_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payroll_adjustment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    pay_head_type_id = table.Column<int>(type: "integer", nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    reason = table.Column<string>(type: "citext", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    applied_payslip_id = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_adjustment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payroll_adjustment_pay_head_type_pay_head_type_id",
                        column: x => x.pay_head_type_id,
                        principalTable: "pay_head_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_payroll_adjustment_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "personal_info",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    first_name = table.Column<string>(type: "citext", nullable: true),
                    last_name = table.Column<string>(type: "citext", nullable: true),
                    father_name = table.Column<string>(type: "citext", nullable: true),
                    father_phone = table.Column<string>(type: "citext", nullable: true),
                    father_nid = table.Column<string>(type: "citext", nullable: true),
                    father_nid_attachment = table.Column<string>(type: "citext", nullable: true),
                    mother_name = table.Column<string>(type: "citext", nullable: true),
                    mother_phone = table.Column<string>(type: "citext", nullable: true),
                    mother_nid = table.Column<string>(type: "citext", nullable: true),
                    mother_nid_attachment = table.Column<string>(type: "citext", nullable: true),
                    dob = table.Column<long>(type: "bigint", nullable: true),
                    local_guardian_name = table.Column<string>(type: "citext", nullable: true),
                    local_guardian_phone = table.Column<string>(type: "citext", nullable: true),
                    gender = table.Column<int>(type: "integer", nullable: true),
                    religion = table.Column<int>(type: "integer", nullable: true),
                    marital_status = table.Column<int>(type: "integer", nullable: true),
                    national_id = table.Column<string>(type: "citext", nullable: true),
                    primary_mobile = table.Column<string>(type: "citext", nullable: true),
                    secondary_mobile = table.Column<string>(type: "citext", nullable: true),
                    nid_attachment = table.Column<string>(type: "citext", nullable: true),
                    emergency_contact = table.Column<string>(type: "citext", nullable: true),
                    blood_group = table.Column<int>(type: "integer", nullable: true),
                    present_address = table.Column<string>(type: "citext", nullable: true),
                    permanent_address = table.Column<string>(type: "citext", nullable: true),
                    cv_attachment = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personal_info", x => x.Id);
                    table.ForeignKey(
                        name: "FK_personal_info_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "resignation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    last_working_date = table.Column<long>(type: "bigint", nullable: false),
                    reason = table.Column<string>(type: "citext", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    reviewed_by = table.Column<int>(type: "integer", nullable: true),
                    reviewed_at = table.Column<long>(type: "bigint", nullable: true),
                    review_note = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resignation", x => x.Id);
                    table.ForeignKey(
                        name: "FK_resignation_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "salary_structure",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: true),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salary_structure", x => x.Id);
                    table.ForeignKey(
                        name: "FK_salary_structure_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "time_clock",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pre_clock_time = table.Column<long>(type: "bigint", nullable: true),
                    clock_start_time = table.Column<long>(type: "bigint", nullable: true),
                    clock_end_time = table.Column<long>(type: "bigint", nullable: true),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    clockin_request_ip = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    clockout_request_ip = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    clockin_location = table.Column<string>(type: "citext", nullable: true),
                    clockout_location = table.Column<string>(type: "citext", nullable: true),
                    clockin_latitude = table.Column<decimal>(type: "numeric(9,6)", nullable: true),
                    clockin_longitude = table.Column<decimal>(type: "numeric(9,6)", nullable: true),
                    clockout_latitude = table.Column<decimal>(type: "numeric(9,6)", nullable: true),
                    clockout_longitude = table.Column<decimal>(type: "numeric(9,6)", nullable: true),
                    total_clock_duration = table.Column<int>(type: "integer", nullable: true),
                    total_break_duration = table.Column<int>(type: "integer", nullable: true),
                    total_break_taken = table.Column<int>(type: "integer", nullable: true),
                    is_manually_edited = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_clock", x => x.Id);
                    table.ForeignKey(
                        name: "FK_time_clock_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_connection",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    connection_id = table.Column<string>(type: "citext", nullable: false),
                    device_info = table.Column<string>(type: "citext", nullable: true),
                    last_seen = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_connection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_connection_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "candidates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    job_circular_id = table.Column<int>(type: "integer", nullable: true),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    phone = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    phone_key = table.Column<string>(type: "citext", maxLength: 20, nullable: true),
                    source = table.Column<int>(type: "integer", nullable: false),
                    source_message_id = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    cv_file = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    cv_original_name = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    current_company = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    current_position = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    experience_years = table.Column<decimal>(type: "numeric(4,1)", nullable: true),
                    current_salary = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    expected_salary = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    education = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    skills = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    address = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    summary = table.Column<string>(type: "citext", nullable: true),
                    cover_letter = table.Column<string>(type: "citext", nullable: true),
                    user_id = table.Column<int>(type: "integer", nullable: true),
                    notes = table.Column<string>(type: "citext", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    ai_status = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_candidates_job_circulars_job_circular_id",
                        column: x => x.job_circular_id,
                        principalTable: "job_circulars",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "hiring_steps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    job_circular_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    step_type = table.Column<int>(type: "integer", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    pass_mark = table.Column<decimal>(type: "numeric(8,2)", nullable: true),
                    condition_note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hiring_steps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_hiring_steps_job_circulars_job_circular_id",
                        column: x => x.job_circular_id,
                        principalTable: "job_circulars",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payslip",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    payroll_run_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    gross_salary = table.Column<decimal>(type: "numeric", nullable: false),
                    calendar_days = table.Column<int>(type: "integer", nullable: false),
                    working_days = table.Column<int>(type: "integer", nullable: false),
                    present_days = table.Column<decimal>(type: "numeric", nullable: false),
                    paid_leave_days = table.Column<decimal>(type: "numeric", nullable: false),
                    absent_days = table.Column<decimal>(type: "numeric", nullable: false),
                    late_count = table.Column<int>(type: "integer", nullable: false),
                    late_deduction_days = table.Column<decimal>(type: "numeric", nullable: false),
                    per_day_rate = table.Column<decimal>(type: "numeric", nullable: false),
                    total_earnings = table.Column<decimal>(type: "numeric", nullable: false),
                    total_deductions = table.Column<decimal>(type: "numeric", nullable: false),
                    net_pay = table.Column<decimal>(type: "numeric", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payslip", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payslip_payroll_run_payroll_run_id",
                        column: x => x.payroll_run_id,
                        principalTable: "payroll_run",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_payslip_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "commission_rule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    participant_type = table.Column<int>(type: "integer", nullable: false),
                    purpose = table.Column<int>(type: "integer", nullable: true),
                    role_id = table.Column<int>(type: "integer", nullable: true),
                    department_id = table.Column<int>(type: "integer", nullable: true),
                    user_id = table.Column<int>(type: "integer", nullable: true),
                    mode = table.Column<int>(type: "integer", nullable: false),
                    percentage = table.Column<decimal>(type: "numeric", nullable: true),
                    fixed_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    self_generated_bonus_percentage = table.Column<decimal>(type: "numeric", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    description = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commission_rule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_commission_rule_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_commission_rule_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_commission_rule_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "product_basic_info",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    title = table.Column<string>(type: "citext", nullable: true),
                    referrer = table.Column<int>(type: "integer", nullable: true),
                    referrer_name = table.Column<string>(type: "citext", nullable: true),
                    referrer_phone = table.Column<string>(type: "citext", nullable: true),
                    seller_name = table.Column<string>(type: "citext", nullable: true),
                    seller_phone = table.Column<string>(type: "citext", nullable: true),
                    purpose = table.Column<int>(type: "integer", nullable: false),
                    product_type = table.Column<int>(type: "integer", nullable: false, defaultValue: 2),
                    property_type_id = table.Column<int>(type: "integer", nullable: false),
                    city_id = table.Column<int>(type: "integer", nullable: false),
                    area_id = table.Column<int>(type: "integer", nullable: false),
                    zone_id = table.Column<int>(type: "integer", nullable: false),
                    road = table.Column<string>(type: "citext", nullable: false),
                    house_no = table.Column<string>(type: "citext", nullable: false),
                    asking_price = table.Column<string>(type: "citext", nullable: true),
                    service_charge = table.Column<string>(type: "citext", nullable: true),
                    ownership_type = table.Column<int>(type: "integer", nullable: true),
                    size = table.Column<string>(type: "citext", nullable: true),
                    measurement_unit_id = table.Column<int>(type: "integer", nullable: true),
                    land_size = table.Column<string>(type: "citext", nullable: false),
                    land_mou_unit_id = table.Column<int>(type: "integer", nullable: false),
                    facing = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    road_size = table.Column<string>(type: "citext", nullable: true),
                    bed_room = table.Column<string>(type: "citext", nullable: true),
                    bath_room = table.Column<string>(type: "citext", nullable: true),
                    balcony = table.Column<string>(type: "citext", nullable: true),
                    parking = table.Column<string>(type: "citext", nullable: true),
                    servant_room = table.Column<bool>(type: "boolean", nullable: true),
                    servant_bath = table.Column<bool>(type: "boolean", nullable: true),
                    titas_gas = table.Column<bool>(type: "boolean", nullable: true),
                    no_of_elevator = table.Column<string>(type: "citext", nullable: true),
                    electricity_backup = table.Column<bool>(type: "boolean", nullable: true),
                    building_storied = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    available_floor = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    available_unit = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    handover_year = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    unit_per_floor = table.Column<string>(type: "citext", nullable: true),
                    construction_status = table.Column<int>(type: "integer", nullable: true),
                    developer_id = table.Column<int>(type: "integer", nullable: true),
                    is_occupied = table.Column<bool>(type: "boolean", nullable: true),
                    registration_status = table.Column<int>(type: "integer", nullable: true),
                    time_of_rent = table.Column<long>(type: "bigint", nullable: true),
                    dc_id = table.Column<int>(type: "integer", nullable: false),
                    product_person_id = table.Column<int>(type: "integer", nullable: true),
                    branch_id = table.Column<int>(type: "integer", nullable: false),
                    role_id = table.Column<int>(type: "integer", nullable: false),
                    remarks = table.Column<string>(type: "citext", nullable: true),
                    public_description = table.Column<string>(type: "citext", nullable: true),
                    duplicate_phone_note = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    duplicate_phone_of = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_basic_info", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_basic_info_areas_area_id",
                        column: x => x.area_id,
                        principalTable: "areas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_developer_company_developer_id",
                        column: x => x.developer_id,
                        principalTable: "developer_company",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_product_basic_info_measurement_units_measurement_unit_id",
                        column: x => x.measurement_unit_id,
                        principalTable: "measurement_units",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_product_basic_info_property_type_property_type_id",
                        column: x => x.property_type_id,
                        principalTable: "property_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_users_dc_id",
                        column: x => x.dc_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_basic_info_users_product_person_id",
                        column: x => x.product_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_product_basic_info_zones_zone_id",
                        column: x => x.zone_id,
                        principalTable: "zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    role_id = table.Column<int>(type: "integer", nullable: false),
                    branch_id = table.Column<int>(type: "integer", nullable: true),
                    assign_by = table.Column<int>(type: "integer", nullable: false),
                    assign_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_roles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_roles_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "menu_permission",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    is_write = table.Column<bool>(type: "boolean", nullable: false),
                    is_delete = table.Column<bool>(type: "boolean", nullable: false),
                    is_print = table.Column<bool>(type: "boolean", nullable: false),
                    role_id = table.Column<int>(type: "integer", nullable: false),
                    menu_id = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menu_permission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_menu_permission_menus_menu_id",
                        column: x => x.menu_id,
                        principalTable: "menus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_menu_permission_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "message_attachment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    message_id = table.Column<int>(type: "integer", nullable: false),
                    file_url = table.Column<string>(type: "citext", nullable: false),
                    file_name = table.Column<string>(type: "citext", nullable: true),
                    file_size = table.Column<long>(type: "bigint", nullable: false),
                    content_type = table.Column<string>(type: "citext", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_message_attachment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_message_attachment_message_message_id",
                        column: x => x.message_id,
                        principalTable: "message",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "message_read_receipt",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    message_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    read_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_message_read_receipt", x => x.Id);
                    table.ForeignKey(
                        name: "FK_message_read_receipt_message_message_id",
                        column: x => x.message_id,
                        principalTable: "message",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "employee_salary",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    gross_salary = table.Column<decimal>(type: "numeric", nullable: false),
                    salary_structure_id = table.Column<int>(type: "integer", nullable: true),
                    effective_from = table.Column<long>(type: "bigint", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    note = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_salary", x => x.Id);
                    table.ForeignKey(
                        name: "FK_employee_salary_salary_structure_salary_structure_id",
                        column: x => x.salary_structure_id,
                        principalTable: "salary_structure",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_employee_salary_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "salary_structure_item",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    salary_structure_id = table.Column<int>(type: "integer", nullable: false),
                    pay_head_type_id = table.Column<int>(type: "integer", nullable: false),
                    percentage = table.Column<decimal>(type: "numeric", nullable: true),
                    fixed_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salary_structure_item", x => x.Id);
                    table.ForeignKey(
                        name: "FK_salary_structure_item_pay_head_type_pay_head_type_id",
                        column: x => x.pay_head_type_id,
                        principalTable: "pay_head_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_salary_structure_item_salary_structure_salary_structure_id",
                        column: x => x.salary_structure_id,
                        principalTable: "salary_structure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "time_clock_edit_log",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    time_clock_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    old_clock_start_time = table.Column<long>(type: "bigint", nullable: true),
                    new_clock_start_time = table.Column<long>(type: "bigint", nullable: true),
                    old_clock_end_time = table.Column<long>(type: "bigint", nullable: true),
                    new_clock_end_time = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_clock_edit_log", x => x.Id);
                    table.ForeignKey(
                        name: "FK_time_clock_edit_log_time_clock_time_clock_id",
                        column: x => x.time_clock_id,
                        principalTable: "time_clock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "time_clock_event",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    break_start_time = table.Column<long>(type: "bigint", nullable: true),
                    break_end_time = table.Column<long>(type: "bigint", nullable: true),
                    total_break_duration = table.Column<int>(type: "integer", nullable: true),
                    note = table.Column<string>(type: "citext", nullable: true),
                    time_clock_id = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_clock_event", x => x.Id);
                    table.ForeignKey(
                        name: "FK_time_clock_event_time_clock_time_clock_id",
                        column: x => x.time_clock_id,
                        principalTable: "time_clock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "candidate_letters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    candidate_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    reference_no = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    designation = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    department = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    salary = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    joining_date = table.Column<long>(type: "bigint", nullable: true),
                    valid_until = table.Column<long>(type: "bigint", nullable: true),
                    body = table.Column<string>(type: "citext", nullable: false),
                    signatory_name = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    signatory_title = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    sent_at = table.Column<long>(type: "bigint", nullable: true),
                    responded_at = table.Column<long>(type: "bigint", nullable: true),
                    response_note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_letters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_candidate_letters_candidates_candidate_id",
                        column: x => x.candidate_id,
                        principalTable: "candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "candidate_messages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    candidate_id = table.Column<int>(type: "integer", nullable: false),
                    candidate_step_id = table.Column<int>(type: "integer", nullable: true),
                    channel = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    to_address = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    subject = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    body = table.Column<string>(type: "citext", nullable: true),
                    error = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_messages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_candidate_messages_candidates_candidate_id",
                        column: x => x.candidate_id,
                        principalTable: "candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "candidate_steps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    candidate_id = table.Column<int>(type: "integer", nullable: false),
                    hiring_step_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    scheduled_at = table.Column<long>(type: "bigint", nullable: true),
                    venue = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    interviewer = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    score = table.Column<decimal>(type: "numeric(8,2)", nullable: true),
                    remark = table.Column<string>(type: "citext", nullable: true),
                    decided_by = table.Column<int>(type: "integer", nullable: true),
                    decided_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_steps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_candidate_steps_candidates_candidate_id",
                        column: x => x.candidate_id,
                        principalTable: "candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_candidate_steps_hiring_steps_hiring_step_id",
                        column: x => x.hiring_step_id,
                        principalTable: "hiring_steps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payslip_line",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    payslip_id = table.Column<int>(type: "integer", nullable: false),
                    pay_head_type_id = table.Column<int>(type: "integer", nullable: false),
                    line_type = table.Column<int>(type: "integer", nullable: false),
                    label = table.Column<string>(type: "citext", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    source_adjustment_id = table.Column<int>(type: "integer", nullable: true),
                    source_sale_commission_id = table.Column<int>(type: "integer", nullable: true),
                    note = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payslip_line", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payslip_line_pay_head_type_pay_head_type_id",
                        column: x => x.pay_head_type_id,
                        principalTable: "pay_head_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_payslip_line_payslip_payslip_id",
                        column: x => x.payslip_id,
                        principalTable: "payslip",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_feature",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<int>(type: "integer", nullable: false),
                    terrace = table.Column<bool>(type: "boolean", nullable: false),
                    planter = table.Column<bool>(type: "boolean", nullable: false),
                    lobby_in_building = table.Column<bool>(type: "boolean", nullable: false),
                    double_giazed_windows = table.Column<bool>(type: "boolean", nullable: false),
                    central_air_con = table.Column<bool>(type: "boolean", nullable: false),
                    electricity_backup = table.Column<bool>(type: "boolean", nullable: false),
                    flooring = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    elevator_in_building = table.Column<bool>(type: "boolean", nullable: false),
                    no_of_elevator = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    service_elevator = table.Column<bool>(type: "boolean", nullable: false),
                    furnished = table.Column<bool>(type: "boolean", nullable: false),
                    twenty_four_hour_help_desk = table.Column<bool>(type: "boolean", nullable: false),
                    prayer_room = table.Column<bool>(type: "boolean", nullable: false),
                    other_rooms = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    waiting_area = table.Column<bool>(type: "boolean", nullable: false),
                    storage_area = table.Column<bool>(type: "boolean", nullable: false),
                    community_space = table.Column<bool>(type: "boolean", nullable: false),
                    business_center = table.Column<bool>(type: "boolean", nullable: false),
                    conference_room = table.Column<bool>(type: "boolean", nullable: false),
                    intercom = table.Column<bool>(type: "boolean", nullable: false),
                    atm_facilities = table.Column<bool>(type: "boolean", nullable: false),
                    other_facilities = table.Column<string>(type: "citext", nullable: false),
                    barbeque_area = table.Column<bool>(type: "boolean", nullable: false),
                    day_care_center = table.Column<bool>(type: "boolean", nullable: false),
                    first_aid_medical_center = table.Column<bool>(type: "boolean", nullable: false),
                    gym = table.Column<bool>(type: "boolean", nullable: false),
                    lawn_or_garden = table.Column<bool>(type: "boolean", nullable: false),
                    swimming_pool = table.Column<bool>(type: "boolean", nullable: false),
                    steam_room = table.Column<bool>(type: "boolean", nullable: false),
                    jacuzzi = table.Column<bool>(type: "boolean", nullable: false),
                    sports_area = table.Column<bool>(type: "boolean", nullable: false),
                    nearby_schools = table.Column<string>(type: "citext", nullable: false),
                    nearby_hospitals = table.Column<string>(type: "citext", nullable: false),
                    nearby_shopping_mall = table.Column<string>(type: "citext", nullable: false),
                    airport_distance = table.Column<decimal>(type: "numeric", maxLength: 50, nullable: false),
                    nearby_public_transport = table.Column<string>(type: "citext", nullable: false),
                    other_nearby_places = table.Column<string>(type: "citext", nullable: false),
                    pet_policy = table.Column<bool>(type: "boolean", nullable: false),
                    maintenance_staff = table.Column<bool>(type: "boolean", nullable: false),
                    canteen = table.Column<bool>(type: "boolean", nullable: false),
                    laundry = table.Column<bool>(type: "boolean", nullable: false),
                    cleaning_services = table.Column<bool>(type: "boolean", nullable: false),
                    interior = table.Column<bool>(type: "boolean", nullable: false),
                    cctv_security = table.Column<bool>(type: "boolean", nullable: false),
                    fire_exit = table.Column<bool>(type: "boolean", nullable: false),
                    fire_extenguisher = table.Column<bool>(type: "boolean", nullable: false),
                    fire_hose = table.Column<bool>(type: "boolean", nullable: false),
                    sprinkler = table.Column<bool>(type: "boolean", nullable: false),
                    guard = table.Column<bool>(type: "boolean", nullable: false),
                    visitor_log = table.Column<bool>(type: "boolean", nullable: false),
                    fire_alarm = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_feature", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_feature_product_basic_info_property_id",
                        column: x => x.property_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_follow_up",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<int>(type: "integer", nullable: false),
                    follow_up_type = table.Column<int>(type: "integer", nullable: false),
                    follow_up_date = table.Column<long>(type: "bigint", nullable: false),
                    is_completed = table.Column<bool>(type: "boolean", nullable: false),
                    completed_note = table.Column<string>(type: "citext", nullable: true),
                    url = table.Column<string>(type: "citext", nullable: true),
                    remarks = table.Column<string>(type: "citext", nullable: true),
                    media_request_id = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_follow_up", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_follow_up_product_basic_info_property_id",
                        column: x => x.property_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_onboard_activity",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    visited_at = table.Column<long>(type: "bigint", nullable: true),
                    is_published = table.Column<bool>(type: "boolean", nullable: true),
                    remarks = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_onboard_activity", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_onboard_activity_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_price",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    property_id = table.Column<int>(type: "integer", nullable: false),
                    offer_price = table.Column<decimal>(type: "numeric", nullable: false),
                    bottom_price = table.Column<decimal>(type: "numeric", nullable: false),
                    commission_percent = table.Column<decimal>(type: "numeric", nullable: true),
                    commission_fixed = table.Column<decimal>(type: "numeric", nullable: false),
                    commission_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    property_channel = table.Column<int>(type: "integer", nullable: false),
                    company_name = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    contact_person = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    contact_phone_no = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    agreement_upload = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_price", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_price_product_basic_info_property_id",
                        column: x => x.property_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sale",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    sale_date = table.Column<long>(type: "bigint", nullable: false),
                    total_commission = table.Column<decimal>(type: "numeric", nullable: false),
                    net_commission = table.Column<decimal>(type: "numeric", nullable: false),
                    branch_id = table.Column<int>(type: "integer", nullable: false),
                    sale_person_id = table.Column<int>(type: "integer", nullable: false),
                    product_person_id = table.Column<int>(type: "integer", nullable: true),
                    data_collector_id = table.Column<int>(type: "integer", nullable: true),
                    lead_source_person_id = table.Column<int>(type: "integer", nullable: true),
                    manager_id = table.Column<int>(type: "integer", nullable: true),
                    call_center_person_id = table.Column<int>(type: "integer", nullable: true),
                    accounts_person_id = table.Column<int>(type: "integer", nullable: true),
                    hr_person_id = table.Column<int>(type: "integer", nullable: true),
                    legal_person_id = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    confirmed_at = table.Column<long>(type: "bigint", nullable: true),
                    confirmed_by = table.Column<int>(type: "integer", nullable: true),
                    note = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_users_accounts_person_id",
                        column: x => x.accounts_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_call_center_person_id",
                        column: x => x.call_center_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_data_collector_id",
                        column: x => x.data_collector_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_hr_person_id",
                        column: x => x.hr_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_lead_source_person_id",
                        column: x => x.lead_source_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_legal_person_id",
                        column: x => x.legal_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_manager_id",
                        column: x => x.manager_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_product_person_id",
                        column: x => x.product_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_sale_person_id",
                        column: x => x.sale_person_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "media_request",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    follow_up_id = table.Column<int>(type: "integer", nullable: true),
                    requested_by = table.Column<int>(type: "integer", nullable: false),
                    request_kind = table.Column<int>(type: "integer", nullable: false),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    shoot_type = table.Column<int>(type: "integer", nullable: false),
                    plan_note = table.Column<string>(type: "citext", maxLength: 2000, nullable: true),
                    preferred_date = table.Column<long>(type: "bigint", nullable: false),
                    scheduled_date = table.Column<long>(type: "bigint", nullable: true),
                    assignee_id = table.Column<int>(type: "integer", nullable: true),
                    shoot_done_at = table.Column<long>(type: "bigint", nullable: true),
                    raw_media_link = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    reshoot_count = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    status_changed_at = table.Column<long>(type: "bigint", nullable: false),
                    remarks = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_request", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_request_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_request_product_follow_up_follow_up_id",
                        column: x => x.follow_up_id,
                        principalTable: "product_follow_up",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_request_users_assignee_id",
                        column: x => x.assignee_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_request_users_requested_by",
                        column: x => x.requested_by,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "sale_commission_entry",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    participant_type = table.Column<int>(type: "integer", nullable: false),
                    commission_rule_id = table.Column<int>(type: "integer", nullable: true),
                    percentage = table.Column<decimal>(type: "numeric", nullable: true),
                    net_commission_base = table.Column<decimal>(type: "numeric", nullable: true),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    applied_payslip_id = table.Column<int>(type: "integer", nullable: true),
                    note = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_commission_entry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_commission_entry_commission_rule_commission_rule_id",
                        column: x => x.commission_rule_id,
                        principalTable: "commission_rule",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_commission_entry_sale_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sale_commission_entry_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_expense",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<int>(type: "integer", nullable: false),
                    label = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_expense", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_expense_sale_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sale_individual_commission",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    note = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_individual_commission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_individual_commission_sale_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sale_individual_commission_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_marketing_person",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_marketing_person", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_marketing_person_sale_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sale_marketing_person_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_support_staff_person",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_support_staff_person", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_support_staff_person_sale_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sale_support_staff_person_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ad_campaign",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    request_id = table.Column<int>(type: "integer", nullable: true),
                    product_id = table.Column<int>(type: "integer", nullable: true),
                    name = table.Column<string>(type: "citext", maxLength: 300, nullable: false),
                    platform = table.Column<int>(type: "integer", nullable: false),
                    objective = table.Column<int>(type: "integer", nullable: false),
                    budget_type = table.Column<int>(type: "integer", nullable: false),
                    budget_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    planned_start_at = table.Column<long>(type: "bigint", nullable: true),
                    planned_end_at = table.Column<long>(type: "bigint", nullable: true),
                    audience_locations = table.Column<string>(type: "citext", nullable: true),
                    age_min = table.Column<int>(type: "integer", nullable: true),
                    age_max = table.Column<int>(type: "integer", nullable: true),
                    gender = table.Column<int>(type: "integer", nullable: false),
                    audience_interests = table.Column<string>(type: "citext", nullable: true),
                    audience_note = table.Column<string>(type: "citext", maxLength: 2000, nullable: true),
                    primary_text = table.Column<string>(type: "citext", maxLength: 2000, nullable: true),
                    headline = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    description = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    cta = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    image_ids = table.Column<string>(type: "citext", nullable: true),
                    video_link = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    lead_form_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    publish_mode = table.Column<int>(type: "integer", nullable: true),
                    meta_campaign_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    meta_adset_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    meta_creative_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    meta_ad_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    meta_effective_status = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    last_error = table.Column<string>(type: "citext", maxLength: 2000, nullable: true),
                    published_at = table.Column<long>(type: "bigint", nullable: true),
                    published_by = table.Column<int>(type: "integer", nullable: true),
                    source = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    currency = table.Column<string>(type: "citext", maxLength: 3, nullable: true),
                    lead_goal = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    query_assignee_id = table.Column<int>(type: "integer", nullable: true),
                    query_assignee_ids = table.Column<List<int>>(type: "integer[]", nullable: false),
                    query_purpose = table.Column<int>(type: "integer", nullable: true),
                    query_property_type_id = table.Column<int>(type: "integer", nullable: true),
                    query_area_id = table.Column<int>(type: "integer", nullable: true),
                    meta_campaign_name = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    meta_adset_name = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    last_synced_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ad_campaign", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ad_campaign_media_request_request_id",
                        column: x => x.request_id,
                        principalTable: "media_request",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ad_campaign_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "media_edit_task",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    request_id = table.Column<int>(type: "integer", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    assignee_id = table.Column<int>(type: "integer", nullable: true),
                    est_start_at = table.Column<long>(type: "bigint", nullable: true),
                    est_complete_at = table.Column<long>(type: "bigint", nullable: true),
                    completed_at = table.Column<long>(type: "bigint", nullable: true),
                    output_link = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    remarks = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_edit_task", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_edit_task_media_request_request_id",
                        column: x => x.request_id,
                        principalTable: "media_request",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_media_edit_task_users_assignee_id",
                        column: x => x.assignee_id,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "media_request_log",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    request_id = table.Column<int>(type: "integer", nullable: false),
                    from_status = table.Column<int>(type: "integer", nullable: true),
                    to_status = table.Column<int>(type: "integer", nullable: false),
                    old_date = table.Column<long>(type: "bigint", nullable: true),
                    new_date = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_request_log", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_request_log_media_request_request_id",
                        column: x => x.request_id,
                        principalTable: "media_request",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ad_performance_daily",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    campaign_id = table.Column<int>(type: "integer", nullable: false),
                    date = table.Column<int>(type: "integer", nullable: false),
                    impressions = table.Column<long>(type: "bigint", nullable: false),
                    reach = table.Column<long>(type: "bigint", nullable: false),
                    clicks = table.Column<long>(type: "bigint", nullable: false),
                    ctr = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    spend = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    leads = table.Column<int>(type: "integer", nullable: false),
                    cost_per_lead = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    cpc = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    cpm = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    frequency = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    link_clicks = table.Column<long>(type: "bigint", nullable: false),
                    outbound_clicks = table.Column<long>(type: "bigint", nullable: false),
                    messages = table.Column<int>(type: "integer", nullable: false),
                    results = table.Column<int>(type: "integer", nullable: false),
                    cost_per_result = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    raw_json = table.Column<string>(type: "citext", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ad_performance_daily", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ad_performance_daily_ad_campaign_campaign_id",
                        column: x => x.campaign_id,
                        principalTable: "ad_campaign",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ad_queries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    meta_leadgen_id = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    source = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    property_inquiry_id = table.Column<int>(type: "integer", nullable: true),
                    meta_ad_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    meta_form_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    ad_campaign_id = table.Column<int>(type: "integer", nullable: true),
                    product_id = table.Column<int>(type: "integer", nullable: true),
                    client_name = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    form_answers = table.Column<string>(type: "citext", nullable: true),
                    received_at = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    stage = table.Column<int>(type: "integer", nullable: true),
                    assignee_id = table.Column<int>(type: "integer", nullable: true),
                    assigned_at = table.Column<long>(type: "bigint", nullable: true),
                    due_at = table.Column<long>(type: "bigint", nullable: true),
                    overdue_notified = table.Column<bool>(type: "boolean", nullable: false),
                    first_contact_at = table.Column<long>(type: "bigint", nullable: true),
                    last_contact_at = table.Column<long>(type: "bigint", nullable: true),
                    contact_count = table.Column<int>(type: "integer", nullable: false),
                    lead_id = table.Column<int>(type: "integer", nullable: true),
                    duplicate_of_query_id = table.Column<int>(type: "integer", nullable: true),
                    sales_person_id = table.Column<int>(type: "integer", nullable: true),
                    closed_at = table.Column<long>(type: "bigint", nullable: true),
                    remarks = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ad_queries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ad_queries_ad_campaign_ad_campaign_id",
                        column: x => x.ad_campaign_id,
                        principalTable: "ad_campaign",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "leads",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    client_id = table.Column<int>(type: "integer", nullable: false),
                    client_requirement_id = table.Column<int>(type: "integer", nullable: false),
                    ClientType = table.Column<int>(type: "integer", nullable: true),
                    source_id = table.Column<int>(type: "integer", nullable: false),
                    affiliate_name = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    affiliate_phone = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    comment = table.Column<string>(type: "citext", nullable: true),
                    ad_campaign_id = table.Column<int>(type: "integer", nullable: true),
                    meta_ad_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    meta_leadgen_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    voice_note_file = table.Column<string>(type: "citext", maxLength: 64, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_leads_ad_campaign_ad_campaign_id",
                        column: x => x.ad_campaign_id,
                        principalTable: "ad_campaign",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_leads_client_information_client_id",
                        column: x => x.client_id,
                        principalTable: "client_information",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leads_client_requirment_client_requirement_id",
                        column: x => x.client_requirement_id,
                        principalTable: "client_requirment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leads_lead_source_source_id",
                        column: x => x.source_id,
                        principalTable: "lead_source",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "property_submissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "citext", maxLength: 32, nullable: false),
                    source = table.Column<int>(type: "integer", nullable: false),
                    ad_campaign_id = table.Column<int>(type: "integer", nullable: true),
                    meta_leadgen_id = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    level = table.Column<int>(type: "integer", nullable: false),
                    completion_score = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "citext", maxLength: 255, nullable: false),
                    phone = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    phone_key = table.Column<string>(type: "citext", maxLength: 20, nullable: true),
                    whatsapp = table.Column<string>(type: "citext", maxLength: 20, nullable: true),
                    email = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    preferred_contact = table.Column<string>(type: "citext", maxLength: 16, nullable: true),
                    purpose = table.Column<int>(type: "integer", nullable: true),
                    property_type_id = table.Column<int>(type: "integer", nullable: true),
                    city_id = table.Column<int>(type: "integer", nullable: true),
                    area_id = table.Column<int>(type: "integer", nullable: true),
                    location_text = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    address = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", nullable: true),
                    size = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    measurement_unit_id = table.Column<int>(type: "integer", nullable: true),
                    price = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    price_negotiable = table.Column<bool>(type: "boolean", nullable: true),
                    bedrooms = table.Column<int>(type: "integer", nullable: true),
                    bathrooms = table.Column<int>(type: "integer", nullable: true),
                    balconies = table.Column<int>(type: "integer", nullable: true),
                    floor = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    facing = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    condition = table.Column<int>(type: "integer", nullable: true),
                    ownership_type = table.Column<int>(type: "integer", nullable: true),
                    description = table.Column<string>(type: "citext", maxLength: 4000, nullable: true),
                    amenities = table.Column<string>(type: "citext", nullable: true),
                    ai_assisted = table.Column<bool>(type: "boolean", nullable: false),
                    assigned_to = table.Column<int>(type: "integer", nullable: true),
                    priority = table.Column<int>(type: "integer", nullable: false),
                    next_action_at = table.Column<long>(type: "bigint", nullable: true),
                    overdue_notified = table.Column<bool>(type: "boolean", nullable: false),
                    first_contact_at = table.Column<long>(type: "bigint", nullable: true),
                    last_contact_at = table.Column<long>(type: "bigint", nullable: true),
                    contact_count = table.Column<int>(type: "integer", nullable: false),
                    onboarding_assignee_id = table.Column<int>(type: "integer", nullable: true),
                    onboarding_assigned_at = table.Column<long>(type: "bigint", nullable: true),
                    onboarding_assigned_by = table.Column<int>(type: "integer", nullable: true),
                    onboarding_note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    rejected_reason = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    is_possible_duplicate = table.Column<bool>(type: "boolean", nullable: false),
                    duplicate_reason = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    duplicate_of_id = table.Column<int>(type: "integer", nullable: true),
                    converted_product_id = table.Column<int>(type: "integer", nullable: true),
                    client_hash = table.Column<string>(type: "citext", maxLength: 64, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_submissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_property_submissions_ad_campaign_ad_campaign_id",
                        column: x => x.ad_campaign_id,
                        principalTable: "ad_campaign",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_areas_area_id",
                        column: x => x.area_id,
                        principalTable: "areas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_measurement_units_measurement_unit_id",
                        column: x => x.measurement_unit_id,
                        principalTable: "measurement_units",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_product_basic_info_converted_product_id",
                        column: x => x.converted_product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_property_type_property_type_id",
                        column: x => x.property_type_id,
                        principalTable: "property_type",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_users_assigned_to",
                        column: x => x.assigned_to,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_property_submissions_users_onboarding_assignee_id",
                        column: x => x.onboarding_assignee_id,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "media_publish_task",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    edit_task_id = table.Column<int>(type: "integer", nullable: true),
                    request_id = table.Column<int>(type: "integer", nullable: true),
                    product_id = table.Column<int>(type: "integer", nullable: true),
                    work_item_id = table.Column<int>(type: "integer", nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "citext", maxLength: 300, nullable: false),
                    output_link = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    editor_id = table.Column<int>(type: "integer", nullable: true),
                    edited_at = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    platforms = table.Column<int>(type: "integer", nullable: false),
                    post_links = table.Column<string>(type: "citext", maxLength: 4000, nullable: true),
                    note = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    handled_by = table.Column<int>(type: "integer", nullable: true),
                    handled_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_publish_task", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_publish_task_media_edit_task_edit_task_id",
                        column: x => x.edit_task_id,
                        principalTable: "media_edit_task",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_publish_task_media_work_items_work_item_id",
                        column: x => x.work_item_id,
                        principalTable: "media_work_items",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_publish_task_users_editor_id",
                        column: x => x.editor_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_publish_task_users_handled_by",
                        column: x => x.handled_by,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ad_query_activities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    query_id = table.Column<int>(type: "integer", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    next_follow_up_at = table.Column<long>(type: "bigint", nullable: true),
                    assignee_id = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ad_query_activities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ad_query_activities_ad_queries_query_id",
                        column: x => x.query_id,
                        principalTable: "ad_queries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lead_activities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lead_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    assign_to = table.Column<int>(type: "integer", nullable: true),
                    activity_at = table.Column<long>(type: "bigint", nullable: true),
                    price_match = table.Column<long>(type: "bigint", nullable: true),
                    offered_price = table.Column<long>(type: "bigint", nullable: true),
                    products = table.Column<int[]>(type: "integer[]", nullable: true),
                    token_amount = table.Column<long>(type: "bigint", nullable: true),
                    remarks = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_activities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lead_activities_leads_lead_id",
                        column: x => x.lead_id,
                        principalTable: "leads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lead_follow_up",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lead_id = table.Column<int>(type: "integer", nullable: false),
                    follow_up_type = table.Column<int>(type: "integer", nullable: false),
                    follow_up_date = table.Column<long>(type: "bigint", nullable: false),
                    is_completed = table.Column<bool>(type: "boolean", nullable: false),
                    property_ids = table.Column<int[]>(type: "integer[]", nullable: true),
                    completed_note = table.Column<string>(type: "citext", nullable: true),
                    completed_date = table.Column<long>(type: "bigint", nullable: true),
                    url = table.Column<string>(type: "citext", nullable: true),
                    remarks = table.Column<string>(type: "citext", nullable: true),
                    is_auto_created = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_follow_up", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lead_follow_up_leads_lead_id",
                        column: x => x.lead_id,
                        principalTable: "leads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lead_follow_up_sla",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lead_id = table.Column<int>(type: "integer", nullable: false),
                    lead_activity_id = table.Column<int>(type: "integer", nullable: true),
                    assigned_to = table.Column<int>(type: "integer", nullable: false),
                    assigned_at = table.Column<long>(type: "bigint", nullable: false),
                    due_at = table.Column<long>(type: "bigint", nullable: false),
                    limit_minutes = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    followed_up_at = table.Column<long>(type: "bigint", nullable: true),
                    response_minutes = table.Column<int>(type: "integer", nullable: true),
                    is_backfilled = table.Column<bool>(type: "boolean", nullable: false),
                    missed_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_follow_up_sla", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lead_follow_up_sla_leads_lead_id",
                        column: x => x.lead_id,
                        principalTable: "leads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lead_junk_requests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lead_id = table.Column<int>(type: "integer", nullable: false),
                    requested_by = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "citext", maxLength: 1000, nullable: false),
                    reviewer_id = table.Column<int>(type: "integer", nullable: false),
                    follow_up_id = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    decided_by = table.Column<int>(type: "integer", nullable: true),
                    decided_at = table.Column<long>(type: "bigint", nullable: true),
                    decision_note = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    reassigned_to = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_junk_requests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lead_junk_requests_leads_lead_id",
                        column: x => x.lead_id,
                        principalTable: "leads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "property_submission_history",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    submission_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    from_status = table.Column<int>(type: "integer", nullable: true),
                    to_status = table.Column<int>(type: "integer", nullable: true),
                    note = table.Column<string>(type: "citext", maxLength: 2000, nullable: true),
                    next_action_at = table.Column<long>(type: "bigint", nullable: true),
                    related_user_id = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_submission_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_property_submission_history_property_submissions_submission~",
                        column: x => x.submission_id,
                        principalTable: "property_submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "property_submission_images",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    submission_id = table.Column<int>(type: "integer", nullable: false),
                    file_name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    original_name = table.Column<string>(type: "citext", maxLength: 255, nullable: true),
                    content_type = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    sort = table.Column<int>(type: "integer", nullable: false),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_submission_images", x => x.Id);
                    table.ForeignKey(
                        name: "FK_property_submission_images_property_submissions_submission_~",
                        column: x => x.submission_id,
                        principalTable: "property_submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lead_registration",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lead_id = table.Column<int>(type: "integer", nullable: false),
                    lead_activity_id = table.Column<int>(type: "integer", nullable: false),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    seller_id = table.Column<int>(type: "integer", nullable: false),
                    registration_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    commission_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    registered_at = table.Column<long>(type: "bigint", nullable: false),
                    remarks = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lead_registration", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lead_registration_lead_activities_lead_activity_id",
                        column: x => x.lead_activity_id,
                        principalTable: "lead_activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_lead_registration_leads_lead_id",
                        column: x => x.lead_id,
                        principalTable: "leads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_lead_registration_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "areas",
                columns: new[] { "Id", "city_id", "content_key", "created_at", "created_by", "image_url", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 1, "area_bashundhara", 0L, 0, "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e16776af8.jpg", "Bashundhara", "বসুন্ধরা", 1, null, null },
                    { 2, 1, "area_uttara", 0L, 0, "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e65e02c57.jpg", "Uttara", "উত্তরা", 3, null, null },
                    { 3, 1, "area_gulshan", 0L, 0, "https://propertyindexbd.com/property-index-back-end/public/uploads/65b8e2f012fb3.jpg", "Gulshan", "গুলশান", 2, null, null },
                    { 4, 1, "area_banani", 0L, 0, "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e65e02c57.jpg", "Banani", "বনানী", 4, null, null }
                });

            migrationBuilder.InsertData(
                table: "branches",
                columns: new[] { "Id", "address", "created_at", "created_by", "name", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, "Uttara, Dhaka", 0L, 0, "Uttara", null, null },
                    { 2, "Rupayan Shopping Square, Unit-E7 (Lift-7),\r\nPlot-C2, Block-G, Bashundhara R/A, Dhaka, Bangladesh", 0L, 0, "Bashundhara", null, null }
                });

            migrationBuilder.InsertData(
                table: "cities",
                columns: new[] { "Id", "content_key", "created_at", "created_by", "district_id", "image_url", "name", "name_bn", "updated_at", "updated_by" },
                values: new object[] { 1, "city_dhaka", 0L, 0, null, "https://images.pexels.com/photos/34043522/pexels-photo-34043522.jpeg", "Dhaka", "ঢাকা", null, null });

            migrationBuilder.InsertData(
                table: "departments",
                columns: new[] { "Id", "created_at", "created_by", "name", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, "Administration", null, null },
                    { 2, 0L, 0, "Sales", null, null },
                    { 3, 0L, 0, "Product", null, null },
                    { 4, 0L, 0, "Marketing", null, null },
                    { 5, 0L, 0, "IT", null, null },
                    { 6, 0L, 0, "Executive Management", null, null }
                });

            migrationBuilder.InsertData(
                table: "developer_company",
                columns: new[] { "Id", "created_at", "created_by", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, "JBS HOLDINGS LIMITED", "জেবিএস হোল্ডিংস লিমিটেড", 1, null, null },
                    { 2, 0L, 0, "JCX Developments Ltd.", "জেসিএক্স ডেভেলপমেন্টস লিমিটেড", 2, null, null },
                    { 3, 0L, 0, "JAPASTY COMPANY LTD.", "জাপাসটি কোম্পানি লিমিটেড", 3, null, null },
                    { 4, 0L, 0, "Doyel Development Properties Ltd", "দোয়েল ডেভেলপমেন্ট প্রপার্টিজ লিমিটেড", 4, null, null },
                    { 5, 0L, 0, "Asset Developments & Holdings Ltd", "অ্যাসেট ডেভেলপমেন্টস অ্যান্ড হোল্ডিংস লিমিটেড", 5, null, null },
                    { 6, 0L, 0, "The Structural Engineers Limited", "দ্য স্ট্রাকচারাল ইঞ্জিনিয়ার্স লিমিটেড", 6, null, null },
                    { 7, 0L, 0, "Basic Builders Limited", "বেসিক বিল্ডার্স লিমিটেড", 7, null, null },
                    { 8, 0L, 0, "Mybd Developments", "মাইবিডি ডেভেলপমেন্টস", 8, null, null },
                    { 9, 0L, 0, "Sheltech (Pvt.) Ltd.", "শেলটেক (প্রাঃ) লিমিটেড", 9, null, null },
                    { 10, 0L, 0, "Building technology & ideas ltd - bti", "বিল্ডিং টেকনোলজি এন্ড আইডিয়াস লিমিটেড - বিটিআই", 10, null, null },
                    { 11, 0L, 0, "Shanta Holdings", "শান্তা হোল্ডিংস", 11, null, null },
                    { 12, 0L, 0, "Reliance Holdings Ltd.", "রিলায়েন্স হোল্ডিংস লিমিটেড", 12, null, null }
                });

            migrationBuilder.InsertData(
                table: "lead_source",
                columns: new[] { "Id", "created_at", "created_by", "name", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, "Facebook", 1, null, null },
                    { 2, 0L, 0, "Bikroy", 2, null, null },
                    { 3, 0L, 0, "WhatsApp", 3, null, null },
                    { 4, 0L, 0, "Incomming Call", 4, null, null },
                    { 5, 0L, 0, "YouTube", 5, null, null },
                    { 6, 0L, 0, "Website", 6, null, null },
                    { 7, 0L, 0, "LinkedIn", 7, null, null },
                    { 8, 0L, 0, "In House", 8, null, null },
                    { 9, 0L, 0, "Existint Client", 9, null, null },
                    { 10, 0L, 0, "Reference", 10, null, null },
                    { 11, 0L, 0, "Offline Marketing", 11, null, null },
                    { 12, 0L, 0, "News Paper", 12, null, null },
                    { 13, 0L, 0, "Instagram", 13, null, null },
                    { 14, 0L, 0, "SMS Marketing", 14, null, null }
                });

            migrationBuilder.InsertData(
                table: "measurement_units",
                columns: new[] { "Id", "created_at", "created_by", "for_Land", "is_default", "name", "name_bn", "short_name", "short_name_bn", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, true, true, "Katha", "কাঠা", "Katha", "কাঠা", null, null },
                    { 2, 0L, 0, false, false, "Bigha", "বিঘা", "Bigha", "বিঘা", null, null },
                    { 3, 0L, 0, false, false, "Decimal", "শতক", "Dec", "শতক", null, null },
                    { 4, 0L, 0, false, false, "Acre", "একর", "Acre", "একর", null, null },
                    { 5, 0L, 0, false, false, "Hectare", "হেক্টর", "Ha", "হেক্টর", null, null },
                    { 6, 0L, 0, false, false, "Square Meter", "বর্গমিটার", "m²", "বর্গমিটার", null, null },
                    { 7, 0L, 0, false, true, "Square Feet", "বর্গফুট", "sqft", "বর্গফুট", null, null },
                    { 8, 0L, 0, false, false, "Square Meter", "বর্গমিটার", "sqm", "বর্গমিটার", null, null },
                    { 9, 0L, 0, false, false, "Square Yard", "বর্গগজ", "sqyd", "বর্গগজ", null, null }
                });

            migrationBuilder.InsertData(
                table: "property_type",
                columns: new[] { "Id", "created_at", "created_by", "is_land", "name", "property_category", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 0L, 0, true, "Land", 1, null, null },
                    { 2, 0L, 0, true, "Land", 2, null, null },
                    { 3, 0L, 0, false, "Flat", 1, null, null },
                    { 4, 0L, 0, false, "Flat", 2, null, null },
                    { 5, 0L, 0, false, "Building", 1, null, null },
                    { 6, 0L, 0, false, "Building", 2, null, null },
                    { 8, 0L, 0, false, "Room", 1, null, null },
                    { 10, 0L, 0, false, "Penthouse", 1, null, null },
                    { 11, 0L, 0, false, "Duplex", 1, null, null },
                    { 12, 0L, 0, false, "Duplex", 2, null, null },
                    { 13, 0L, 0, false, "Triplex", 1, null, null },
                    { 14, 0L, 0, false, "Triplex", 2, null, null },
                    { 15, 0L, 0, false, "Plazas", 1, null, null },
                    { 16, 0L, 0, false, "Plazas", 2, null, null },
                    { 17, 0L, 0, false, "Space", 2, null, null },
                    { 18, 0L, 0, false, "Office", 2, null, null },
                    { 19, 0L, 0, false, "Warehouse", 2, null, null },
                    { 20, 0L, 0, false, "Factory", 2, null, null }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "access_level", "created_at", "created_by", "department_id", "name", "updated_at", "updated_by" },
                values: new object[] { 1, 100, 0L, 0, null, "Super Admin", null, null });

            migrationBuilder.InsertData(
                table: "users",
                columns: new[] { "Id", "address", "alternative_phone", "ConversationId", "created_at", "created_by", "dob", "email", "employee_id", "img_url", "is_active", "is_profile_verified", "is_super", "joining_date", "last_working_date", "name", "password", "phone", "profile_verified_at", "profile_verified_by", "updated_at", "updated_by" },
                values: new object[] { 1, null, null, null, 0L, 0, null, "pi.probix@gmail.com", null, null, null, false, true, null, null, "Super Admin", "1234@", "01911562317", null, null, null, null });

            migrationBuilder.InsertData(
                table: "zones",
                columns: new[] { "Id", "area_id", "created_at", "created_by", "image_url", "name", "name_bn", "serial_no", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 1, 1, 0L, 0, null, "Block A", "ব্লক এ", 1, null, null },
                    { 2, 1, 0L, 0, null, "Block B", "ব্লক বি", 2, null, null },
                    { 3, 1, 0L, 0, null, "Block C", "ব্লক সি", 3, null, null },
                    { 4, 1, 0L, 0, null, "Block D", "ব্লক ডি", 4, null, null },
                    { 5, 1, 0L, 0, null, "Block E", "ব্লক ই", 5, null, null },
                    { 6, 1, 0L, 0, null, "Block F", "ব্লক এফ", 6, null, null },
                    { 7, 1, 0L, 0, null, "Block G", "ব্লক জি", 7, null, null },
                    { 8, 1, 0L, 0, null, "Block H", "ব্লক এইচ", 8, null, null },
                    { 9, 1, 0L, 0, null, "Block I", "ব্লক আই", 9, null, null },
                    { 10, 1, 0L, 0, null, "Block J", "ব্লক জে", 10, null, null },
                    { 11, 1, 0L, 0, null, "Block K", "ব্লক কে", 11, null, null },
                    { 12, 1, 0L, 0, null, "Block L", "ব্লক এল", 12, null, null },
                    { 13, 1, 0L, 0, null, "Block M", "ব্লক এম", 13, null, null },
                    { 14, 1, 0L, 0, null, "Block N", "ব্লক এন", 14, null, null },
                    { 15, 1, 0L, 0, null, "Block O", "ব্লক ও", 15, null, null },
                    { 16, 1, 0L, 0, null, "Block P", "ব্লক পি", 16, null, null },
                    { 17, 2, 0L, 0, null, "Sector 1", "সেক্টর ১", 1, null, null },
                    { 18, 2, 0L, 0, null, "Sector 2", "সেক্টর ২", 2, null, null },
                    { 19, 2, 0L, 0, null, "Sector 3", "সেক্টর ৩", 3, null, null },
                    { 20, 2, 0L, 0, null, "Sector 4", "সেক্টর ৪", 4, null, null },
                    { 21, 2, 0L, 0, null, "Sector 5", "সেক্টর ৫", 5, null, null },
                    { 22, 2, 0L, 0, null, "Sector 6", "সেক্টর ৬", 6, null, null },
                    { 23, 2, 0L, 0, null, "Sector 7", "সেক্টর ৭", 7, null, null },
                    { 25, 2, 0L, 0, null, "Sector 9", "সেক্টর ৯", 9, null, null },
                    { 26, 2, 0L, 0, null, "Sector 10", "সেক্টর ১০", 10, null, null },
                    { 27, 2, 0L, 0, null, "Sector 11", "সেক্টর ১১", 11, null, null },
                    { 28, 2, 0L, 0, null, "Sector 12", "সেক্টর ১২", 12, null, null },
                    { 29, 2, 0L, 0, null, "Sector 13", "সেক্টর ১৩", 13, null, null },
                    { 30, 2, 0L, 0, null, "Sector 14", "সেক্টর ১৪", 14, null, null },
                    { 31, 2, 0L, 0, null, "Sector 16", "সেক্টর ১৫", 15, null, null },
                    { 32, 2, 0L, 0, null, "Sector 15", "সেক্টর ১৬", 16, null, null },
                    { 33, 3, 0L, 0, null, "Gulsan 1", "গুলশান ১", 1, null, null },
                    { 34, 3, 0L, 0, null, "Gulsan 2", "গুলশান ২", 2, null, null },
                    { 35, 3, 0L, 0, null, "North Gulsan", "নর্থ গুলশান", 3, null, null },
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
                    { 47, 4, 0L, 0, null, "Block L", "ব্লক এল", 12, null, null },
                    { 48, 1, 0L, 0, null, "Block I Extention", "ব্লক আই এক্সটেনশন", 17, null, null },
                    { 49, 1, 0L, 0, null, "Block N Extention", "ব্লক এন এক্সটেনশন", 18, null, null },
                    { 50, 1, 0L, 0, null, "Block P Extention", "ব্লক পি এক্সটেনশন", 19, null, null },
                    { 51, 2, 0L, 0, null, "Sector 17", "সেক্টর ১৭", 17, null, null },
                    { 52, 2, 0L, 0, null, "Sector 18", "সেক্টর ১৮", 18, null, null }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "access_level", "created_at", "created_by", "department_id", "name", "updated_at", "updated_by" },
                values: new object[,]
                {
                    { 2, 100, 0L, 0, 1, "Managing Director", null, null },
                    { 3, 100, 0L, 0, 1, "Head of Operation", null, null },
                    { 4, 1, 0L, 0, 2, "Sales Advisor", null, null },
                    { 5, 2, 0L, 0, 2, "Sales Manager", null, null },
                    { 6, 3, 0L, 0, 2, "Head of Sales", null, null },
                    { 7, 1, 0L, 0, 3, "Data Collector", null, null },
                    { 8, 2, 0L, 0, 3, "Product Advisor", null, null },
                    { 9, 3, 0L, 0, 3, "Product Manager", null, null },
                    { 10, 4, 0L, 0, 3, "Head of Product", null, null },
                    { 11, 4, 0L, 0, 4, "QC Supervisor", null, null },
                    { 12, 1, 0L, 0, 4, "Customer Care Executive", null, null },
                    { 13, 2, 0L, 0, 4, "Marketing Executive", null, null },
                    { 14, 3, 0L, 0, 4, "Marketing Manager", null, null },
                    { 16, 0, 0L, 0, 4, "Senior Creative Designer", null, null },
                    { 17, 0, 0L, 0, 4, "Visual Designer", null, null },
                    { 18, 0, 0L, 0, 4, "Content Writter", null, null },
                    { 19, 0, 0L, 0, 4, "SEO Expert", null, null },
                    { 20, 0, 0L, 0, 4, "Marketing & Communication", null, null },
                    { 21, 1, 0L, 0, 6, "HR Executive", null, null },
                    { 22, 0, 0L, 0, 6, "Admin", null, null },
                    { 23, 1, 0L, 0, 6, "Accounts", null, null },
                    { 24, 0, 0L, 0, 6, "Advocate", null, null },
                    { 25, 0, 0L, 0, 6, "Support Staff", null, null },
                    { 30, 0, 0L, 0, 5, "Software Developer", null, null },
                    { 31, 1, 0L, 0, 2, "Product & Sales", null, null }
                });

            migrationBuilder.InsertData(
                table: "user_roles",
                columns: new[] { "Id", "assign_at", "assign_by", "branch_id", "role_id", "updated_at", "updated_by", "user_id" },
                values: new object[] { 1, 0L, 0, null, 1, null, null, 1 });

            migrationBuilder.CreateIndex(
                name: "IX_ad_campaign_meta_ad_id",
                table: "ad_campaign",
                column: "meta_ad_id",
                unique: true,
                filter: "\"meta_ad_id\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ad_campaign_product_id",
                table: "ad_campaign",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_ad_campaign_request_id",
                table: "ad_campaign",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "IX_ad_campaign_status",
                table: "ad_campaign",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_ad_performance_daily_campaign_id_date",
                table: "ad_performance_daily",
                columns: new[] { "campaign_id", "date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_ad_campaign_id",
                table: "ad_queries",
                column: "ad_campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_assignee_id_status",
                table: "ad_queries",
                columns: new[] { "assignee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_meta_leadgen_id",
                table: "ad_queries",
                column: "meta_leadgen_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_phone",
                table: "ad_queries",
                column: "phone");

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_property_inquiry_id",
                table: "ad_queries",
                column: "property_inquiry_id");

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_status_due_at",
                table: "ad_queries",
                columns: new[] { "status", "due_at" });

            migrationBuilder.CreateIndex(
                name: "IX_ad_query_activities_query_id",
                table: "ad_query_activities",
                column: "query_id");

            migrationBuilder.CreateIndex(
                name: "IX_areas_content_key",
                table: "areas",
                column: "content_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_candidate_letters_candidate_id_type",
                table: "candidate_letters",
                columns: new[] { "candidate_id", "type" });

            migrationBuilder.CreateIndex(
                name: "IX_candidate_letters_reference_no",
                table: "candidate_letters",
                column: "reference_no",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_candidate_messages_candidate_id",
                table: "candidate_messages",
                column: "candidate_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidate_steps_candidate_id_hiring_step_id",
                table: "candidate_steps",
                columns: new[] { "candidate_id", "hiring_step_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_candidate_steps_hiring_step_id",
                table: "candidate_steps",
                column: "hiring_step_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidate_steps_status_scheduled_at",
                table: "candidate_steps",
                columns: new[] { "status", "scheduled_at" });

            migrationBuilder.CreateIndex(
                name: "IX_candidates_email",
                table: "candidates",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "IX_candidates_job_circular_id",
                table: "candidates",
                column: "job_circular_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidates_phone_key",
                table: "candidates",
                column: "phone_key");

            migrationBuilder.CreateIndex(
                name: "IX_candidates_source_message_id",
                table: "candidates",
                column: "source_message_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cities_content_key",
                table: "cities",
                column: "content_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_client_information_phone",
                table: "client_information",
                column: "phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_client_requirment_area_id",
                table: "client_requirment",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "IX_client_requirment_city_id",
                table: "client_requirment",
                column: "city_id");

            migrationBuilder.CreateIndex(
                name: "IX_client_requirment_measurement_unit_id",
                table: "client_requirment",
                column: "measurement_unit_id");

            migrationBuilder.CreateIndex(
                name: "IX_client_requirment_property_type_id",
                table: "client_requirment",
                column: "property_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_client_requirment_purpose",
                table: "client_requirment",
                column: "purpose");

            migrationBuilder.CreateIndex(
                name: "IX_commission_rule_department_id",
                table: "commission_rule",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_commission_rule_role_id",
                table: "commission_rule",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_commission_rule_user_id",
                table: "commission_rule",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_demo_requests_email",
                table: "demo_requests",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "IX_demo_requests_token_hash",
                table: "demo_requests",
                column: "token_hash");

            migrationBuilder.CreateIndex(
                name: "IX_developer_company_name",
                table: "developer_company",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_education_user_id_created_at",
                table: "education",
                columns: new[] { "user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_email_intake_log_message_id",
                table: "email_intake_log",
                column: "message_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_employee_salary_salary_structure_id",
                table: "employee_salary",
                column: "salary_structure_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_salary_user_id",
                table: "employee_salary",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_hiring_steps_job_circular_id_sort_order",
                table: "hiring_steps",
                columns: new[] { "job_circular_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_job_circulars_branch_id",
                table: "job_circulars",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_job_circulars_code",
                table: "job_circulars",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_job_circulars_department_id",
                table: "job_circulars",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_job_circulars_slug",
                table: "job_circulars",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_job_experience_user_id_created_at",
                table: "job_experience",
                columns: new[] { "user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_lead_activities_lead_id_created_at",
                table: "lead_activities",
                columns: new[] { "lead_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_lead_follow_up_lead_id",
                table: "lead_follow_up",
                column: "lead_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_follow_up_sla_lead_id",
                table: "lead_follow_up_sla",
                column: "lead_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_junk_requests_lead_id",
                table: "lead_junk_requests",
                column: "lead_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_lead_activity_id",
                table: "lead_registration",
                column: "lead_activity_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_lead_id",
                table: "lead_registration",
                column: "lead_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_product_id",
                table: "lead_registration",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_registered_at",
                table: "lead_registration",
                column: "registered_at");

            migrationBuilder.CreateIndex(
                name: "IX_lead_registration_seller_id",
                table: "lead_registration",
                column: "seller_id");

            migrationBuilder.CreateIndex(
                name: "IX_lead_source_name",
                table: "lead_source",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_leads_ad_campaign_id",
                table: "leads",
                column: "ad_campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_leads_client_id",
                table: "leads",
                column: "client_id");

            migrationBuilder.CreateIndex(
                name: "IX_leads_client_requirement_id",
                table: "leads",
                column: "client_requirement_id");

            migrationBuilder.CreateIndex(
                name: "IX_leads_meta_leadgen_id",
                table: "leads",
                column: "meta_leadgen_id",
                unique: true,
                filter: "\"meta_leadgen_id\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_leads_source_id",
                table: "leads",
                column: "source_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_leave_type_id",
                table: "leave",
                column: "leave_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_user_id",
                table: "leave",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_balance_leave_type_id",
                table: "leave_balance",
                column: "leave_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_balance_user_id_year",
                table: "leave_balance",
                columns: new[] { "user_id", "year" });

            migrationBuilder.CreateIndex(
                name: "IX_manual_punch_request_approved_by",
                table: "manual_punch_request",
                column: "approved_by");

            migrationBuilder.CreateIndex(
                name: "IX_manual_punch_request_rejected_by",
                table: "manual_punch_request",
                column: "rejected_by");

            migrationBuilder.CreateIndex(
                name: "IX_manual_punch_request_user_id",
                table: "manual_punch_request",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_edit_task_assignee_id_status",
                table: "media_edit_task",
                columns: new[] { "assignee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_media_edit_task_request_id_kind",
                table: "media_edit_task",
                columns: new[] { "request_id", "kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_edit_task_id",
                table: "media_publish_task",
                column: "edit_task_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_editor_id",
                table: "media_publish_task",
                column: "editor_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_handled_by",
                table: "media_publish_task",
                column: "handled_by");

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_status_edited_at",
                table: "media_publish_task",
                columns: new[] { "status", "edited_at" });

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_work_item_id",
                table: "media_publish_task",
                column: "work_item_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_assignee_id",
                table: "media_request",
                column: "assignee_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_follow_up_id",
                table: "media_request",
                column: "follow_up_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_product_id_open",
                table: "media_request",
                column: "product_id",
                unique: true,
                filter: "\"status\" <> 8 AND \"status\" <> 90 AND \"status\" <> 91");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_requested_by",
                table: "media_request",
                column: "requested_by");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_status_scheduled_date",
                table: "media_request",
                columns: new[] { "status", "scheduled_date" });

            migrationBuilder.CreateIndex(
                name: "IX_media_request_log_request_id_created_at",
                table: "media_request_log",
                columns: new[] { "request_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_media_work_items_assignee_id",
                table: "media_work_items",
                column: "assignee_id");

            migrationBuilder.CreateIndex(
                name: "IX_menu_group_content_key",
                table: "menu_group",
                column: "content_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_menu_group_name",
                table: "menu_group",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_menu_permission_menu_id",
                table: "menu_permission",
                column: "menu_id");

            migrationBuilder.CreateIndex(
                name: "IX_menu_permission_role_id",
                table: "menu_permission",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_menus_content_key",
                table: "menus",
                column: "content_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_menus_group_id",
                table: "menus",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_menus_name",
                table: "menus",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_message_conversation_id",
                table: "message",
                column: "conversation_id");

            migrationBuilder.CreateIndex(
                name: "IX_message_sender_id",
                table: "message",
                column: "sender_id");

            migrationBuilder.CreateIndex(
                name: "IX_message_attachment_message_id",
                table: "message_attachment",
                column: "message_id");

            migrationBuilder.CreateIndex(
                name: "IX_message_read_receipt_message_id",
                table: "message_read_receipt",
                column: "message_id");

            migrationBuilder.CreateIndex(
                name: "IX_monthly_target_branch_id",
                table: "monthly_target",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_nav_items_location_parent_id_serial_no",
                table: "nav_items",
                columns: new[] { "location", "parent_id", "serial_no" });

            migrationBuilder.CreateIndex(
                name: "IX_page_meta_page_key",
                table: "page_meta",
                column: "page_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payroll_adjustment_pay_head_type_id",
                table: "payroll_adjustment",
                column: "pay_head_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_adjustment_user_id",
                table: "payroll_adjustment",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_run_branch_id",
                table: "payroll_run",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_run_department_id",
                table: "payroll_run",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_payslip_payroll_run_id",
                table: "payslip",
                column: "payroll_run_id");

            migrationBuilder.CreateIndex(
                name: "IX_payslip_user_id",
                table: "payslip",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payslip_line_pay_head_type_id",
                table: "payslip_line",
                column: "pay_head_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_payslip_line_payslip_id",
                table: "payslip_line",
                column: "payslip_id");

            migrationBuilder.CreateIndex(
                name: "IX_personal_info_user_id",
                table: "personal_info",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_area_id",
                table: "product_basic_info",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_branch_id",
                table: "product_basic_info",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_city_id",
                table: "product_basic_info",
                column: "city_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_dc_id",
                table: "product_basic_info",
                column: "dc_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_developer_id",
                table: "product_basic_info",
                column: "developer_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_measurement_unit_id",
                table: "product_basic_info",
                column: "measurement_unit_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_product_person_id",
                table: "product_basic_info",
                column: "product_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_property_id",
                table: "product_basic_info",
                column: "property_id",
                unique: true,
                filter: "\"property_id\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_property_type_id",
                table: "product_basic_info",
                column: "property_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_purpose",
                table: "product_basic_info",
                column: "purpose");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_role_id",
                table: "product_basic_info",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_zone_id",
                table: "product_basic_info",
                column: "zone_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_feature_property_id",
                table: "product_feature",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_follow_up_property_id",
                table: "product_follow_up",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_image_video_property_id_media_type",
                table: "product_image_video",
                columns: new[] { "property_id", "media_type" });

            migrationBuilder.CreateIndex(
                name: "IX_product_onboard_activity_product_id_created_at",
                table: "product_onboard_activity",
                columns: new[] { "product_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_product_onboard_activity_status_product_id",
                table: "product_onboard_activity",
                columns: new[] { "status", "product_id" });

            migrationBuilder.CreateIndex(
                name: "IX_product_price_property_id",
                table: "product_price",
                column: "property_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submission_history_submission_id",
                table: "property_submission_history",
                column: "submission_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submission_images_submission_id",
                table: "property_submission_images",
                column: "submission_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_ad_campaign_id",
                table: "property_submissions",
                column: "ad_campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_area_id",
                table: "property_submissions",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_assigned_to",
                table: "property_submissions",
                column: "assigned_to");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_city_id",
                table: "property_submissions",
                column: "city_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_code",
                table: "property_submissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_converted_product_id",
                table: "property_submissions",
                column: "converted_product_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_created_at",
                table: "property_submissions",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_measurement_unit_id",
                table: "property_submissions",
                column: "measurement_unit_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_meta_leadgen_id",
                table: "property_submissions",
                column: "meta_leadgen_id",
                unique: true,
                filter: "\"meta_leadgen_id\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_onboarding_assignee_id",
                table: "property_submissions",
                column: "onboarding_assignee_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_phone_key",
                table: "property_submissions",
                column: "phone_key");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_property_type_id",
                table: "property_submissions",
                column: "property_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_status",
                table: "property_submissions",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_status_next_action_at",
                table: "property_submissions",
                columns: new[] { "status", "next_action_at" });

            migrationBuilder.CreateIndex(
                name: "IX_property_tags_tag_property_id",
                table: "property_tags",
                columns: new[] { "tag", "property_id" });

            migrationBuilder.CreateIndex(
                name: "IX_resignation_user_id",
                table: "resignation",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_roles_department_id",
                table: "roles",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_salary_structure_user_id",
                table: "salary_structure",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_salary_structure_item_pay_head_type_id",
                table: "salary_structure_item",
                column: "pay_head_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_salary_structure_item_salary_structure_id",
                table: "salary_structure_item",
                column: "salary_structure_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_accounts_person_id",
                table: "sale",
                column: "accounts_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_branch_id",
                table: "sale",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_call_center_person_id",
                table: "sale",
                column: "call_center_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_data_collector_id",
                table: "sale",
                column: "data_collector_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_hr_person_id",
                table: "sale",
                column: "hr_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_lead_source_person_id",
                table: "sale",
                column: "lead_source_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_legal_person_id",
                table: "sale",
                column: "legal_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_manager_id",
                table: "sale",
                column: "manager_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_product_id",
                table: "sale",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_product_person_id",
                table: "sale",
                column: "product_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_sale_person_id",
                table: "sale",
                column: "sale_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_commission_entry_commission_rule_id",
                table: "sale_commission_entry",
                column: "commission_rule_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_commission_entry_sale_id",
                table: "sale_commission_entry",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_commission_entry_user_id",
                table: "sale_commission_entry",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_expense_sale_id",
                table: "sale_expense",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_individual_commission_sale_id",
                table: "sale_individual_commission",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_individual_commission_user_id",
                table: "sale_individual_commission",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_marketing_person_sale_id",
                table: "sale_marketing_person",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_marketing_person_user_id",
                table: "sale_marketing_person",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_support_staff_person_sale_id",
                table: "sale_support_staff_person",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_support_staff_person_user_id",
                table: "sale_support_staff_person",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_site_blocks_page_key_section_key_serial_no",
                table: "site_blocks",
                columns: new[] { "page_key", "section_key", "serial_no" });

            migrationBuilder.CreateIndex(
                name: "IX_site_sections_page_key_section_key",
                table: "site_sections",
                columns: new[] { "page_key", "section_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_text_overrides_namespace_text_key",
                table: "text_overrides",
                columns: new[] { "namespace", "text_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_time_clock_user_id",
                table: "time_clock",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_time_clock_edit_log_time_clock_id",
                table: "time_clock_edit_log",
                column: "time_clock_id");

            migrationBuilder.CreateIndex(
                name: "IX_time_clock_event_time_clock_id",
                table: "time_clock_event",
                column: "time_clock_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_connection_user_id",
                table: "user_connection",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_otp_phone",
                table: "user_otp",
                column: "phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_branch_id",
                table: "user_roles",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_role_id",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_user_id",
                table: "user_roles",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_ConversationId",
                table: "users",
                column: "ConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_phone",
                table: "users",
                column: "phone",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_conversation_last_message_at",
                table: "whatsapp_conversation",
                column: "last_message_at");

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_conversation_visitor_token_hash",
                table: "whatsapp_conversation",
                column: "visitor_token_hash",
                unique: true,
                filter: "\"visitor_token_hash\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_conversation_wa_id",
                table: "whatsapp_conversation",
                column: "wa_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_message_conversation_id_sent_at",
                table: "whatsapp_message",
                columns: new[] { "conversation_id", "sent_at" });

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_message_wa_message_id",
                table: "whatsapp_message",
                column: "wa_message_id",
                unique: true,
                filter: "\"wa_message_id\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "about_us");

            migrationBuilder.DropTable(
                name: "about_us_galleries");

            migrationBuilder.DropTable(
                name: "ad_performance_daily");

            migrationBuilder.DropTable(
                name: "ad_query_activities");

            migrationBuilder.DropTable(
                name: "add_property_forms");

            migrationBuilder.DropTable(
                name: "area_guide_details");

            migrationBuilder.DropTable(
                name: "area_guide_lists");

            migrationBuilder.DropTable(
                name: "area_guide_options");

            migrationBuilder.DropTable(
                name: "area_highlights");

            migrationBuilder.DropTable(
                name: "banner_sections");

            migrationBuilder.DropTable(
                name: "blog_banners");

            migrationBuilder.DropTable(
                name: "blog_categories");

            migrationBuilder.DropTable(
                name: "blog_comments");

            migrationBuilder.DropTable(
                name: "blog_posts");

            migrationBuilder.DropTable(
                name: "candidate_letters");

            migrationBuilder.DropTable(
                name: "candidate_messages");

            migrationBuilder.DropTable(
                name: "candidate_steps");

            migrationBuilder.DropTable(
                name: "career_pages");

            migrationBuilder.DropTable(
                name: "contact_forms");

            migrationBuilder.DropTable(
                name: "contact_pages");

            migrationBuilder.DropTable(
                name: "customer_experiences");

            migrationBuilder.DropTable(
                name: "cv_banks");

            migrationBuilder.DropTable(
                name: "demo_requests");

            migrationBuilder.DropTable(
                name: "device_punch_log");

            migrationBuilder.DropTable(
                name: "education");

            migrationBuilder.DropTable(
                name: "email_intake_log");

            migrationBuilder.DropTable(
                name: "employee_salary");

            migrationBuilder.DropTable(
                name: "faqs");

            migrationBuilder.DropTable(
                name: "gallery_albums");

            migrationBuilder.DropTable(
                name: "guide_details");

            migrationBuilder.DropTable(
                name: "guide_lists");

            migrationBuilder.DropTable(
                name: "hero_settings");

            migrationBuilder.DropTable(
                name: "hero_slides");

            migrationBuilder.DropTable(
                name: "holidays");

            migrationBuilder.DropTable(
                name: "how_it_works");

            migrationBuilder.DropTable(
                name: "iclock_request_log");

            migrationBuilder.DropTable(
                name: "interior_faqs");

            migrationBuilder.DropTable(
                name: "interior_galleries");

            migrationBuilder.DropTable(
                name: "interior_informations");

            migrationBuilder.DropTable(
                name: "interiors");

            migrationBuilder.DropTable(
                name: "job_cvs");

            migrationBuilder.DropTable(
                name: "job_experience");

            migrationBuilder.DropTable(
                name: "jobs");

            migrationBuilder.DropTable(
                name: "just_call_aways");

            migrationBuilder.DropTable(
                name: "land_profit_bonus_tier");

            migrationBuilder.DropTable(
                name: "lead_follow_up");

            migrationBuilder.DropTable(
                name: "lead_follow_up_sla");

            migrationBuilder.DropTable(
                name: "lead_junk_requests");

            migrationBuilder.DropTable(
                name: "lead_registration");

            migrationBuilder.DropTable(
                name: "leave");

            migrationBuilder.DropTable(
                name: "leave_balance");

            migrationBuilder.DropTable(
                name: "loan_applies");

            migrationBuilder.DropTable(
                name: "loan_banks");

            migrationBuilder.DropTable(
                name: "loan_benefits");

            migrationBuilder.DropTable(
                name: "loan_instructions");

            migrationBuilder.DropTable(
                name: "manual_punch_request");

            migrationBuilder.DropTable(
                name: "media_publish_task");

            migrationBuilder.DropTable(
                name: "media_request_log");

            migrationBuilder.DropTable(
                name: "menu_permission");

            migrationBuilder.DropTable(
                name: "message_attachment");

            migrationBuilder.DropTable(
                name: "message_read_receipt");

            migrationBuilder.DropTable(
                name: "monthly_target");

            migrationBuilder.DropTable(
                name: "nav_items");

            migrationBuilder.DropTable(
                name: "notices");

            migrationBuilder.DropTable(
                name: "notification");

            migrationBuilder.DropTable(
                name: "our_teams");

            migrationBuilder.DropTable(
                name: "page_meta");

            migrationBuilder.DropTable(
                name: "partners");

            migrationBuilder.DropTable(
                name: "payroll_adjustment");

            migrationBuilder.DropTable(
                name: "payslip_line");

            migrationBuilder.DropTable(
                name: "personal_info");

            migrationBuilder.DropTable(
                name: "privacy_policies");

            migrationBuilder.DropTable(
                name: "product_feature");

            migrationBuilder.DropTable(
                name: "product_image_video");

            migrationBuilder.DropTable(
                name: "product_onboard_activity");

            migrationBuilder.DropTable(
                name: "product_price");

            migrationBuilder.DropTable(
                name: "project_inquiries");

            migrationBuilder.DropTable(
                name: "projects");

            migrationBuilder.DropTable(
                name: "property_ads");

            migrationBuilder.DropTable(
                name: "property_ads_products");

            migrationBuilder.DropTable(
                name: "property_inquiries");

            migrationBuilder.DropTable(
                name: "property_submission_history");

            migrationBuilder.DropTable(
                name: "property_submission_images");

            migrationBuilder.DropTable(
                name: "property_tags");

            migrationBuilder.DropTable(
                name: "recipient_group_clients");

            migrationBuilder.DropTable(
                name: "request_property_forms");

            migrationBuilder.DropTable(
                name: "resignation");

            migrationBuilder.DropTable(
                name: "salary_structure_item");

            migrationBuilder.DropTable(
                name: "sale_commission_entry");

            migrationBuilder.DropTable(
                name: "sale_expense");

            migrationBuilder.DropTable(
                name: "sale_individual_commission");

            migrationBuilder.DropTable(
                name: "sale_marketing_person");

            migrationBuilder.DropTable(
                name: "sale_support_staff_person");

            migrationBuilder.DropTable(
                name: "sales_count_tier");

            migrationBuilder.DropTable(
                name: "service_requests");

            migrationBuilder.DropTable(
                name: "site_blocks");

            migrationBuilder.DropTable(
                name: "site_sections");

            migrationBuilder.DropTable(
                name: "site_settings");

            migrationBuilder.DropTable(
                name: "sms_campaigns");

            migrationBuilder.DropTable(
                name: "sms_histories");

            migrationBuilder.DropTable(
                name: "sms_recipient_groups");

            migrationBuilder.DropTable(
                name: "testimonials");

            migrationBuilder.DropTable(
                name: "text_overrides");

            migrationBuilder.DropTable(
                name: "time_clock_edit_log");

            migrationBuilder.DropTable(
                name: "time_clock_event");

            migrationBuilder.DropTable(
                name: "time_clock_settings");

            migrationBuilder.DropTable(
                name: "user_connection");

            migrationBuilder.DropTable(
                name: "user_otp");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "what_we_provides");

            migrationBuilder.DropTable(
                name: "whatsapp_message");

            migrationBuilder.DropTable(
                name: "whatsapp_report_settings");

            migrationBuilder.DropTable(
                name: "why_us");

            migrationBuilder.DropTable(
                name: "ad_queries");

            migrationBuilder.DropTable(
                name: "candidates");

            migrationBuilder.DropTable(
                name: "hiring_steps");

            migrationBuilder.DropTable(
                name: "lead_activities");

            migrationBuilder.DropTable(
                name: "leave_type");

            migrationBuilder.DropTable(
                name: "media_edit_task");

            migrationBuilder.DropTable(
                name: "media_work_items");

            migrationBuilder.DropTable(
                name: "menus");

            migrationBuilder.DropTable(
                name: "message");

            migrationBuilder.DropTable(
                name: "payslip");

            migrationBuilder.DropTable(
                name: "property_submissions");

            migrationBuilder.DropTable(
                name: "pay_head_type");

            migrationBuilder.DropTable(
                name: "salary_structure");

            migrationBuilder.DropTable(
                name: "commission_rule");

            migrationBuilder.DropTable(
                name: "sale");

            migrationBuilder.DropTable(
                name: "time_clock");

            migrationBuilder.DropTable(
                name: "whatsapp_conversation");

            migrationBuilder.DropTable(
                name: "job_circulars");

            migrationBuilder.DropTable(
                name: "leads");

            migrationBuilder.DropTable(
                name: "menu_group");

            migrationBuilder.DropTable(
                name: "payroll_run");

            migrationBuilder.DropTable(
                name: "ad_campaign");

            migrationBuilder.DropTable(
                name: "client_information");

            migrationBuilder.DropTable(
                name: "client_requirment");

            migrationBuilder.DropTable(
                name: "lead_source");

            migrationBuilder.DropTable(
                name: "media_request");

            migrationBuilder.DropTable(
                name: "product_follow_up");

            migrationBuilder.DropTable(
                name: "product_basic_info");

            migrationBuilder.DropTable(
                name: "areas");

            migrationBuilder.DropTable(
                name: "branches");

            migrationBuilder.DropTable(
                name: "cities");

            migrationBuilder.DropTable(
                name: "developer_company");

            migrationBuilder.DropTable(
                name: "measurement_units");

            migrationBuilder.DropTable(
                name: "property_type");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "zones");

            migrationBuilder.DropTable(
                name: "departments");

            migrationBuilder.DropTable(
                name: "conversation");
        }
    }
}
