using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class updateProductBasicEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "electricity_backup",
                table: "product_basic_info",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "no_of_elevator",
                table: "product_basic_info",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "electricity_backup",
                table: "product_basic_info");

            migrationBuilder.DropColumn(
                name: "no_of_elevator",
                table: "product_basic_info");
        }
    }
}
