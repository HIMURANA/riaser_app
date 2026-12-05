using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class CommissionEngineRework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "note",
                table: "sale_commission_entry",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "accounts_person_id",
                table: "sale",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "call_center_person_id",
                table: "sale",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "hr_person_id",
                table: "sale",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "legal_person_id",
                table: "sale",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "manager_id",
                table: "sale",
                type: "int",
                nullable: true);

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

            migrationBuilder.AlterColumn<decimal>(
                name: "percentage",
                table: "commission_rule",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AddColumn<decimal>(
                name: "fixed_amount",
                table: "commission_rule",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "mode",
                table: "commission_rule",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "purpose",
                table: "commission_rule",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "self_generated_bonus_percentage",
                table: "commission_rule",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "land_profit_bonus_tier",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    min_profit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    max_profit = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    bonus_amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_land_profit_bonus_tier", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "monthly_target",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    purpose = table.Column<int>(type: "int", nullable: false),
                    branch_id = table.Column<int>(type: "int", nullable: true),
                    target_amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    effective_from = table.Column<long>(type: "bigint", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_monthly_target", x => x.Id);
                    table.ForeignKey(
                        name: "FK_monthly_target_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "sales_count_tier",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    participant_type = table.Column<int>(type: "int", nullable: false),
                    purpose = table.Column<int>(type: "int", nullable: true),
                    min_ordinal = table.Column<int>(type: "int", nullable: false),
                    max_ordinal = table.Column<int>(type: "int", nullable: true),
                    percentage = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    flat_bonus_amount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_count_tier", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "access_level", "created_at", "created_by", "department_id", "name", "updated_at", "updated_by" },
                values: new object[] { 31, 1, 0L, 0, 2, "Product & Sales", null, null });

            migrationBuilder.CreateIndex(
                name: "IX_sale_accounts_person_id",
                table: "sale",
                column: "accounts_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_call_center_person_id",
                table: "sale",
                column: "call_center_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_hr_person_id",
                table: "sale",
                column: "hr_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_legal_person_id",
                table: "sale",
                column: "legal_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_manager_id",
                table: "sale",
                column: "manager_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_marketing_person_id",
                table: "sale",
                column: "marketing_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_support_staff_person_id",
                table: "sale",
                column: "support_staff_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_monthly_target_branch_id",
                table: "monthly_target",
                column: "branch_id");

            migrationBuilder.AddForeignKey(
                name: "FK_sale_users_accounts_person_id",
                table: "sale",
                column: "accounts_person_id",
                principalTable: "users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_sale_users_call_center_person_id",
                table: "sale",
                column: "call_center_person_id",
                principalTable: "users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_sale_users_hr_person_id",
                table: "sale",
                column: "hr_person_id",
                principalTable: "users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_sale_users_legal_person_id",
                table: "sale",
                column: "legal_person_id",
                principalTable: "users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_sale_users_manager_id",
                table: "sale",
                column: "manager_id",
                principalTable: "users",
                principalColumn: "Id");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_accounts_person_id",
                table: "sale");

            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_call_center_person_id",
                table: "sale");

            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_hr_person_id",
                table: "sale");

            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_legal_person_id",
                table: "sale");

            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_manager_id",
                table: "sale");

            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_marketing_person_id",
                table: "sale");

            migrationBuilder.DropForeignKey(
                name: "FK_sale_users_support_staff_person_id",
                table: "sale");

            migrationBuilder.DropTable(
                name: "land_profit_bonus_tier");

            migrationBuilder.DropTable(
                name: "monthly_target");

            migrationBuilder.DropTable(
                name: "sales_count_tier");

            migrationBuilder.DropIndex(
                name: "IX_sale_accounts_person_id",
                table: "sale");

            migrationBuilder.DropIndex(
                name: "IX_sale_call_center_person_id",
                table: "sale");

            migrationBuilder.DropIndex(
                name: "IX_sale_hr_person_id",
                table: "sale");

            migrationBuilder.DropIndex(
                name: "IX_sale_legal_person_id",
                table: "sale");

            migrationBuilder.DropIndex(
                name: "IX_sale_manager_id",
                table: "sale");

            migrationBuilder.DropIndex(
                name: "IX_sale_marketing_person_id",
                table: "sale");

            migrationBuilder.DropIndex(
                name: "IX_sale_support_staff_person_id",
                table: "sale");

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: 31);

            migrationBuilder.DropColumn(
                name: "note",
                table: "sale_commission_entry");

            migrationBuilder.DropColumn(
                name: "accounts_person_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "call_center_person_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "hr_person_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "legal_person_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "manager_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "marketing_person_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "support_staff_person_id",
                table: "sale");

            migrationBuilder.DropColumn(
                name: "fixed_amount",
                table: "commission_rule");

            migrationBuilder.DropColumn(
                name: "mode",
                table: "commission_rule");

            migrationBuilder.DropColumn(
                name: "purpose",
                table: "commission_rule");

            migrationBuilder.DropColumn(
                name: "self_generated_bonus_percentage",
                table: "commission_rule");

            migrationBuilder.AlterColumn<decimal>(
                name: "percentage",
                table: "commission_rule",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);
        }
    }
}
