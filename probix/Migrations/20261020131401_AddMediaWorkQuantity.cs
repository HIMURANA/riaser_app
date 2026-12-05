using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaWorkQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "quantity",
                table: "media_work_items",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "quantity",
                table: "media_work_items");
        }
    }
}
