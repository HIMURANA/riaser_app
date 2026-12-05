using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddCommissionAndSaleEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "source_sale_commission_id",
                table: "payslip_line",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "commission_rule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    participant_type = table.Column<int>(type: "int", nullable: false),
                    role_id = table.Column<int>(type: "int", nullable: true),
                    department_id = table.Column<int>(type: "int", nullable: true),
                    user_id = table.Column<int>(type: "int", nullable: true),
                    percentage = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commission_rule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_commission_rule_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_commission_rule_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_commission_rule_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "sale",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    product_id = table.Column<int>(type: "int", nullable: false),
                    month = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    sale_date = table.Column<long>(type: "bigint", nullable: false),
                    sale_price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    purchase_cost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    gross_profit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    net_profit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    sale_person_id = table.Column<int>(type: "int", nullable: false),
                    product_person_id = table.Column<int>(type: "int", nullable: true),
                    data_collector_id = table.Column<int>(type: "int", nullable: true),
                    lead_source_person_id = table.Column<int>(type: "int", nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    confirmed_at = table.Column<long>(type: "bigint", nullable: true),
                    confirmed_by = table.Column<int>(type: "int", nullable: true),
                    note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_users_data_collector_id",
                        column: x => x.data_collector_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_lead_source_person_id",
                        column: x => x.lead_source_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_product_person_id",
                        column: x => x.product_person_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_users_sale_person_id",
                        column: x => x.sale_person_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_commission_entry",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sale_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    participant_type = table.Column<int>(type: "int", nullable: false),
                    commission_rule_id = table.Column<int>(type: "int", nullable: true),
                    percentage = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    net_profit_base = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    month = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    applied_payslip_id = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_commission_entry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_commission_entry_commission_rule_commission_rule_id",
                        column: x => x.commission_rule_id,
                        principalTable: "commission_rule",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_sale_commission_entry_sale_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sale_commission_entry_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_expense",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sale_id = table.Column<int>(type: "int", nullable: false),
                    label = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_expense", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_expense_sale_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sale_individual_commission",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sale_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_individual_commission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sale_individual_commission_sale_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sale",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_sale_individual_commission_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_commission_rule_department_id",
                table: "commission_rule",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_commission_rule_role_id",
                table: "commission_rule",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_commission_rule_user_id",
                table: "commission_rule",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_data_collector_id",
                table: "sale",
                column: "data_collector_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_lead_source_person_id",
                table: "sale",
                column: "lead_source_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_product_id",
                table: "sale",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_product_person_id",
                table: "sale",
                column: "product_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_sale_person_id",
                table: "sale",
                column: "sale_person_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_commission_entry_commission_rule_id",
                table: "sale_commission_entry",
                column: "commission_rule_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_commission_entry_sale_id",
                table: "sale_commission_entry",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_commission_entry_user_id",
                table: "sale_commission_entry",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_expense_sale_id",
                table: "sale_expense",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_individual_commission_sale_id",
                table: "sale_individual_commission",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_sale_individual_commission_user_id",
                table: "sale_individual_commission",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sale_commission_entry");

            migrationBuilder.DropTable(
                name: "sale_expense");

            migrationBuilder.DropTable(
                name: "sale_individual_commission");

            migrationBuilder.DropTable(
                name: "commission_rule");

            migrationBuilder.DropTable(
                name: "sale");

            migrationBuilder.DropColumn(
                name: "source_sale_commission_id",
                table: "payslip_line");
        }
    }
}
