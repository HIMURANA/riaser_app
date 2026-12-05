using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class addLeaveEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "leave_type",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    is_partial_day_request_allowed = table.Column<bool>(type: "bit", nullable: false),
                    max_days_allowed = table.Column<int>(type: "int", nullable: true),
                    is_leave_in_advance_days_enabled = table.Column<bool>(type: "bit", nullable: false),
                    leave_in_advance_days = table.Column<int>(type: "int", nullable: true),
                    auto_assign_new_employee_enabled = table.Column<bool>(type: "bit", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave_type", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "leave",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    leave_type_id = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    is_approved = table.Column<bool>(type: "bit", nullable: false),
                    is_review_requested = table.Column<bool>(type: "bit", nullable: false),
                    is_review_accepted = table.Column<bool>(type: "bit", nullable: false),
                    approved_by = table.Column<int>(type: "int", nullable: true),
                    approved_at = table.Column<long>(type: "bigint", nullable: true),
                    approved_note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_rejected = table.Column<bool>(type: "bit", nullable: false),
                    rejected_by = table.Column<int>(type: "int", nullable: true),
                    rejected_at = table.Column<long>(type: "bigint", nullable: true),
                    rejected_note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_partial_day_allowed = table.Column<bool>(type: "bit", nullable: false),
                    start_date = table.Column<long>(type: "bigint", nullable: true),
                    end_date = table.Column<long>(type: "bigint", nullable: true),
                    total_leave_duration_mins = table.Column<int>(type: "int", nullable: true),
                    assign_to = table.Column<int>(type: "int", nullable: true),
                    reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave", x => x.Id);
                    table.ForeignKey(
                        name: "FK_leave_leave_type_leave_type_id",
                        column: x => x.leave_type_id,
                        principalTable: "leave_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leave_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "leave_balance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    leave_type_id = table.Column<int>(type: "int", nullable: false),
                    allocated_leave_mins = table.Column<int>(type: "int", nullable: false),
                    remaining_leave_mins = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave_balance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_leave_balance_leave_type_leave_type_id",
                        column: x => x.leave_type_id,
                        principalTable: "leave_type",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_leave_balance_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_leave_leave_type_id",
                table: "leave",
                column: "leave_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_user_id",
                table: "leave",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_balance_leave_type_id",
                table: "leave_balance",
                column: "leave_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_leave_balance_user_id",
                table: "leave_balance",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "leave");

            migrationBuilder.DropTable(
                name: "leave_balance");

            migrationBuilder.DropTable(
                name: "leave_type");
        }
    }
}
