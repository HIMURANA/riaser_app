using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddGuideFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "max_ltv_percent",
                table: "loan_banks",
                type: "decimal(5,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "rate_max",
                table: "loan_banks",
                type: "decimal(6,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "rate_min",
                table: "loan_banks",
                type: "decimal(6,2)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "rates_updated_at",
                table: "loan_banks",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "loan_banks",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tenure_years",
                table: "loan_banks",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "website_url",
                table: "loan_banks",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "intro_bn",
                table: "guide_lists",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "intro_en",
                table: "guide_lists",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "listing_area_id",
                table: "area_guide_lists",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "serial_no",
                table: "area_guide_lists",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "tagline_bn",
                table: "area_guide_lists",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tagline_en",
                table: "area_guide_lists",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "max_ltv_percent",
                table: "loan_banks");

            migrationBuilder.DropColumn(
                name: "rate_max",
                table: "loan_banks");

            migrationBuilder.DropColumn(
                name: "rate_min",
                table: "loan_banks");

            migrationBuilder.DropColumn(
                name: "rates_updated_at",
                table: "loan_banks");

            migrationBuilder.DropColumn(
                name: "source",
                table: "loan_banks");

            migrationBuilder.DropColumn(
                name: "tenure_years",
                table: "loan_banks");

            migrationBuilder.DropColumn(
                name: "website_url",
                table: "loan_banks");

            migrationBuilder.DropColumn(
                name: "intro_bn",
                table: "guide_lists");

            migrationBuilder.DropColumn(
                name: "intro_en",
                table: "guide_lists");

            migrationBuilder.DropColumn(
                name: "listing_area_id",
                table: "area_guide_lists");

            migrationBuilder.DropColumn(
                name: "serial_no",
                table: "area_guide_lists");

            migrationBuilder.DropColumn(
                name: "tagline_bn",
                table: "area_guide_lists");

            migrationBuilder.DropColumn(
                name: "tagline_en",
                table: "area_guide_lists");
        }
    }
}
