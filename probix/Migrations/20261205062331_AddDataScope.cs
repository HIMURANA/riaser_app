using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddDataScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "data_scope",
                table: "menu_permission",
                type: "integer",
                nullable: false,
                defaultValue: 3); // EDataScope.All: existing rows keep seeing everything (AccessKeySeeder narrows the legacy own/branch roles once)
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "data_scope",
                table: "menu_permission");
        }
    }
}
