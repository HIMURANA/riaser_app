using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchAndSalesSpecialization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "branch_id",
                table: "sale",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "sales_specialization",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    purpose = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_specialization", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sales_specialization_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sale_branch_id",
                table: "sale",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_sales_specialization_user_id_purpose",
                table: "sales_specialization",
                columns: new[] { "user_id", "purpose" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_sale_branches_branch_id",
                table: "sale",
                column: "branch_id",
                principalTable: "branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sale_branches_branch_id",
                table: "sale");

            migrationBuilder.DropTable(
                name: "sales_specialization");

            migrationBuilder.DropIndex(
                name: "IX_sale_branch_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "sale");
        }
    }
}
