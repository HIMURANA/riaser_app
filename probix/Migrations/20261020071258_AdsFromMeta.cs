using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AdsFromMeta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "cost_per_result",
                table: "ad_performance_daily",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "cpc",
                table: "ad_performance_daily",
                type: "decimal(12,4)",
                precision: 12,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "cpm",
                table: "ad_performance_daily",
                type: "decimal(12,4)",
                precision: 12,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "frequency",
                table: "ad_performance_daily",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<long>(
                name: "link_clicks",
                table: "ad_performance_daily",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "messages",
                table: "ad_performance_daily",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "outbound_clicks",
                table: "ad_performance_daily",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "results",
                table: "ad_performance_daily",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<int>(
                name: "request_id",
                table: "ad_campaign",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "product_id",
                table: "ad_campaign",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "currency",
                table: "ad_campaign",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meta_adset_name",
                table: "ad_campaign",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meta_campaign_name",
                table: "ad_campaign",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "ad_campaign",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cost_per_result",
                table: "ad_performance_daily");

            migrationBuilder.DropColumn(
                name: "cpc",
                table: "ad_performance_daily");

            migrationBuilder.DropColumn(
                name: "cpm",
                table: "ad_performance_daily");

            migrationBuilder.DropColumn(
                name: "frequency",
                table: "ad_performance_daily");

            migrationBuilder.DropColumn(
                name: "link_clicks",
                table: "ad_performance_daily");

            migrationBuilder.DropColumn(
                name: "messages",
                table: "ad_performance_daily");

            migrationBuilder.DropColumn(
                name: "outbound_clicks",
                table: "ad_performance_daily");

            migrationBuilder.DropColumn(
                name: "results",
                table: "ad_performance_daily");

            migrationBuilder.DropColumn(
                name: "currency",
                table: "ad_campaign");

            migrationBuilder.DropColumn(
                name: "meta_adset_name",
                table: "ad_campaign");

            migrationBuilder.DropColumn(
                name: "meta_campaign_name",
                table: "ad_campaign");

            migrationBuilder.DropColumn(
                name: "source",
                table: "ad_campaign");

            migrationBuilder.AlterColumn<int>(
                name: "request_id",
                table: "ad_campaign",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "product_id",
                table: "ad_campaign",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
