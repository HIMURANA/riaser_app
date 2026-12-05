using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class addProductPersonIdOnProductBasicEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "product_person_id",
                table: "product_basic_info",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_product_person_id",
                table: "product_basic_info",
                column: "product_person_id");

            migrationBuilder.AddForeignKey(
                name: "FK_product_basic_info_users_product_person_id",
                table: "product_basic_info",
                column: "product_person_id",
                principalTable: "users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_product_basic_info_users_product_person_id",
                table: "product_basic_info");

            migrationBuilder.DropIndex(
                name: "IX_product_basic_info_product_person_id",
                table: "product_basic_info");

            migrationBuilder.DropColumn(
                name: "product_person_id",
                table: "product_basic_info");
        }
    }
}
