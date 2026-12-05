using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddMultipleMarketingAndSupportStaffPersons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_marketing_person_id",
                table: "sale");

            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_support_staff_person_id",
                table: "sale");

            migrationBuilder.DropIndex(
                name: "IX_sale_marketing_person_id",
                table: "sale");

            migrationBuilder.DropIndex(
                name: "IX_sale_support_staff_person_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "marketing_person_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "support_staff_person_id",
                table: "sale");

            migrationBuilder.CreateTable(
                name: "sale_marketing_person",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sale_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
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
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sale_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sale_marketing_person");

            migrationBuilder.DropTable(
                name: "sale_support_staff_person");

            migrationBuilder.AddColumn<int>(
                name: "marketing_person_id",
                table: "sale",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "support_staff_person_id",
                table: "sale",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_sale_marketing_person_id",
                table: "sale",
                column: "marketing_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_support_staff_person_id",
                table: "sale",
                column: "support_staff_person_id");

            migrationBuilder.AddForeignKey(
                name: "FK_sale_users_marketing_person_id",
                table: "sale",
                column: "marketing_person_id",
                principalTable: "users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_sale_users_support_staff_person_id",
                table: "sale",
                column: "support_staff_person_id",
                principalTable: "users",
                principalColumn: "Id");
        }
    }
}
