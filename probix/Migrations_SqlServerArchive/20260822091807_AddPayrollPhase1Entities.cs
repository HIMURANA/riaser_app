using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollPhase1Entities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pay_head_type",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    category = table.Column<int>(type: "int", nullable: false),
                    calculation_type = table.Column<int>(type: "int", nullable: false),
                    default_percentage = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    is_system_reserved = table.Column<bool>(type: "bit", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pay_head_type", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "payroll_run",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    month = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    branch_id = table.Column<int>(type: "int", nullable: true),
                    department_id = table.Column<int>(type: "int", nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    generated_at = table.Column<long>(type: "bigint", nullable: false),
                    finalized_at = table.Column<long>(type: "bigint", nullable: true),
                    finalized_by = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_run", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payroll_run_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_payroll_run_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "salary_structure",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: true),
                    is_default = table.Column<bool>(type: "bit", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salary_structure", x => x.Id);
                    table.ForeignKey(
                        name: "FK_salary_structure_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "payroll_adjustment",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    pay_head_type_id = table.Column<int>(type: "int", nullable: false),
                    month = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    applied_payslip_id = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_adjustment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payroll_adjustment_pay_head_type_pay_head_type_id",
                        column: x => x.pay_head_type_id,
                        principalTable: "pay_head_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_payroll_adjustment_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payslip",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    payroll_run_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    month = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    gross_salary = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    calendar_days = table.Column<int>(type: "int", nullable: false),
                    working_days = table.Column<int>(type: "int", nullable: false),
                    present_days = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    paid_leave_days = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    absent_days = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    late_count = table.Column<int>(type: "int", nullable: false),
                    late_deduction_days = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    per_day_rate = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    total_earnings = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    total_deductions = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    net_pay = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payslip", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payslip_payroll_run_payroll_run_id",
                        column: x => x.payroll_run_id,
                        principalTable: "payroll_run",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_payslip_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "employee_salary",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    gross_salary = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    salary_structure_id = table.Column<int>(type: "int", nullable: true),
                    effective_from = table.Column<long>(type: "bigint", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_salary", x => x.Id);
                    table.ForeignKey(
                        name: "FK_employee_salary_salary_structure_salary_structure_id",
                        column: x => x.salary_structure_id,
                        principalTable: "salary_structure",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_employee_salary_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "salary_structure_item",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salary_structure_id = table.Column<int>(type: "int", nullable: false),
                    pay_head_type_id = table.Column<int>(type: "int", nullable: false),
                    percentage = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    fixed_amount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salary_structure_item", x => x.Id);
                    table.ForeignKey(
                        name: "FK_salary_structure_item_pay_head_type_pay_head_type_id",
                        column: x => x.pay_head_type_id,
                        principalTable: "pay_head_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_salary_structure_item_salary_structure_salary_structure_id",
                        column: x => x.salary_structure_id,
                        principalTable: "salary_structure",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payslip_line",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    payslip_id = table.Column<int>(type: "int", nullable: false),
                    pay_head_type_id = table.Column<int>(type: "int", nullable: false),
                    line_type = table.Column<int>(type: "int", nullable: false),
                    label = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    source_adjustment_id = table.Column<int>(type: "int", nullable: true),
                    note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payslip_line", x => x.Id);
                    table.ForeignKey(
                        name: "FK_payslip_line_pay_head_type_pay_head_type_id",
                        column: x => x.pay_head_type_id,
                        principalTable: "pay_head_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_payslip_line_payslip_payslip_id",
                        column: x => x.payslip_id,
                        principalTable: "payslip",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_employee_salary_salary_structure_id",
                table: "employee_salary",
                column: "salary_structure_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_salary_user_id",
                table: "employee_salary",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_adjustment_pay_head_type_id",
                table: "payroll_adjustment",
                column: "pay_head_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_adjustment_user_id",
                table: "payroll_adjustment",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_run_branch_id",
                table: "payroll_run",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_run_department_id",
                table: "payroll_run",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_payslip_payroll_run_id",
                table: "payslip",
                column: "payroll_run_id");

            migrationBuilder.CreateIndex(
                name: "IX_payslip_user_id",
                table: "payslip",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payslip_line_pay_head_type_id",
                table: "payslip_line",
                column: "pay_head_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_payslip_line_payslip_id",
                table: "payslip_line",
                column: "payslip_id");

            migrationBuilder.CreateIndex(
                name: "IX_salary_structure_user_id",
                table: "salary_structure",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_salary_structure_item_pay_head_type_id",
                table: "salary_structure_item",
                column: "pay_head_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_salary_structure_item_salary_structure_id",
                table: "salary_structure_item",
                column: "salary_structure_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "employee_salary");

            migrationBuilder.DropTable(
                name: "payroll_adjustment");

            migrationBuilder.DropTable(
                name: "payslip_line");

            migrationBuilder.DropTable(
                name: "salary_structure_item");

            migrationBuilder.DropTable(
                name: "payslip");

            migrationBuilder.DropTable(
                name: "pay_head_type");

            migrationBuilder.DropTable(
                name: "salary_structure");

            migrationBuilder.DropTable(
                name: "payroll_run");
        }
    }
}
