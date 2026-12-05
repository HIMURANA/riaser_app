using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddAdQueryDuplicate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "duplicate_of_query_id",
                table: "ad_queries",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_phone",
                table: "ad_queries",
                column: "phone");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ad_queries_phone",
                table: "ad_queries");

            migrationBuilder.DropColumn(
                name: "duplicate_of_query_id",
                table: "ad_queries");
        }
    }
}
