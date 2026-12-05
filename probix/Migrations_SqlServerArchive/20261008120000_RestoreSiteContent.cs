using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <summary>
    /// Re-creates the website-content tables (site_sections, site_blocks, area_highlights, property_tags, testimonials) that an earlier
    /// `migrations remove` reverted. Safe on any database: each table is only created when it does not exist yet.
    /// </summary>
    public partial class RestoreSiteContent : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"IF OBJECT_ID(N'site_sections', N'U') IS NULL
BEGIN
EXEC(N'CREATE TABLE [site_sections] (
    [Id] int NOT NULL IDENTITY,
    [page_key] nvarchar(40) NOT NULL,
    [section_key] nvarchar(60) NOT NULL,
    [enabled] bit NOT NULL,
    [serial_no] int NOT NULL,
    [eyebrow_en] nvarchar(200) NULL,
    [eyebrow_bn] nvarchar(200) NULL,
    [title_en] nvarchar(300) NULL,
    [title_bn] nvarchar(300) NULL,
    [subtitle_en] nvarchar(1000) NULL,
    [subtitle_bn] nvarchar(1000) NULL,
    [cta_label_en] nvarchar(120) NULL,
    [cta_label_bn] nvarchar(120) NULL,
    [cta_url] nvarchar(500) NULL,
    [created_by] int NOT NULL,
    [updated_by] int NULL,
    [created_at] bigint NOT NULL,
    [updated_at] bigint NULL,
    CONSTRAINT [PK_site_sections] PRIMARY KEY ([Id])
);');
EXEC(N'CREATE UNIQUE INDEX [IX_site_sections_page_key_section_key] ON [site_sections] ([page_key], [section_key]);');
END");

            migrationBuilder.Sql(@"IF OBJECT_ID(N'site_blocks', N'U') IS NULL
BEGIN
EXEC(N'CREATE TABLE [site_blocks] (
    [Id] int NOT NULL IDENTITY,
    [page_key] nvarchar(40) NOT NULL,
    [section_key] nvarchar(60) NOT NULL,
    [serial_no] int NOT NULL,
    [status] bit NOT NULL,
    [title_en] nvarchar(300) NULL,
    [title_bn] nvarchar(300) NULL,
    [subtitle_en] nvarchar(1000) NULL,
    [subtitle_bn] nvarchar(1000) NULL,
    [body_en] nvarchar(max) NULL,
    [body_bn] nvarchar(max) NULL,
    [icon] nvarchar(60) NULL,
    [image] nvarchar(500) NULL,
    [link_url] nvarchar(500) NULL,
    [cta_en] nvarchar(120) NULL,
    [cta_bn] nvarchar(120) NULL,
    [value] nvarchar(60) NULL,
    [extra_json] nvarchar(max) NULL,
    [created_by] int NOT NULL,
    [updated_by] int NULL,
    [created_at] bigint NOT NULL,
    [updated_at] bigint NULL,
    CONSTRAINT [PK_site_blocks] PRIMARY KEY ([Id])
);');
EXEC(N'CREATE INDEX [IX_site_blocks_page_key_section_key_serial_no] ON [site_blocks] ([page_key], [section_key], [serial_no]);');
END");

            migrationBuilder.Sql(@"IF OBJECT_ID(N'area_highlights', N'U') IS NULL
BEGIN
EXEC(N'CREATE TABLE [area_highlights] (
    [Id] int NOT NULL IDENTITY,
    [area_id] int NOT NULL,
    [name_en] nvarchar(150) NOT NULL,
    [name_bn] nvarchar(150) NULL,
    [slug] nvarchar(150) NULL,
    [tagline_en] nvarchar(300) NULL,
    [tagline_bn] nvarchar(300) NULL,
    [image] nvarchar(500) NULL,
    [is_featured] bit NOT NULL,
    [serial_no] int NOT NULL,
    [status] bit NOT NULL,
    [created_by] int NOT NULL,
    [updated_by] int NULL,
    [created_at] bigint NOT NULL,
    [updated_at] bigint NULL,
    CONSTRAINT [PK_area_highlights] PRIMARY KEY ([Id])
);');

END");

            migrationBuilder.Sql(@"IF OBJECT_ID(N'property_tags', N'U') IS NULL
BEGIN
EXEC(N'CREATE TABLE [property_tags] (
    [Id] int NOT NULL IDENTITY,
    [property_id] nvarchar(40) NOT NULL,
    [tag] nvarchar(20) NOT NULL,
    [serial_no] int NOT NULL,
    [ends_at] bigint NULL,
    [status] bit NOT NULL,
    [created_by] int NOT NULL,
    [updated_by] int NULL,
    [created_at] bigint NOT NULL,
    [updated_at] bigint NULL,
    CONSTRAINT [PK_property_tags] PRIMARY KEY ([Id])
);');
EXEC(N'CREATE INDEX [IX_property_tags_tag_property_id] ON [property_tags] ([tag], [property_id]);');
END");

            migrationBuilder.Sql(@"IF OBJECT_ID(N'testimonials', N'U') IS NULL
BEGIN
EXEC(N'CREATE TABLE [testimonials] (
    [Id] int NOT NULL IDENTITY,
    [name] nvarchar(150) NOT NULL,
    [role_en] nvarchar(200) NULL,
    [role_bn] nvarchar(200) NULL,
    [avatar] nvarchar(500) NULL,
    [quote_en] nvarchar(max) NULL,
    [quote_bn] nvarchar(max) NULL,
    [rating] int NOT NULL,
    [source] nvarchar(40) NULL,
    [serial_no] int NOT NULL,
    [status] bit NOT NULL,
    [created_by] int NOT NULL,
    [updated_by] int NULL,
    [created_at] bigint NOT NULL,
    [updated_at] bigint NULL,
    CONSTRAINT [PK_testimonials] PRIMARY KEY ([Id])
);');

END");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF OBJECT_ID(N'testimonials', N'U') IS NOT NULL DROP TABLE testimonials;");
            migrationBuilder.Sql("IF OBJECT_ID(N'property_tags', N'U') IS NOT NULL DROP TABLE property_tags;");
            migrationBuilder.Sql("IF OBJECT_ID(N'area_highlights', N'U') IS NOT NULL DROP TABLE area_highlights;");
            migrationBuilder.Sql("IF OBJECT_ID(N'site_blocks', N'U') IS NOT NULL DROP TABLE site_blocks;");
            migrationBuilder.Sql("IF OBJECT_ID(N'site_sections', N'U') IS NOT NULL DROP TABLE site_sections;");
        }
    }
}
