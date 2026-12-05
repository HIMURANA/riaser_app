using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddHiringPipeline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "candidate_messages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    candidate_id = table.Column<int>(type: "int", nullable: false),
                    candidate_step_id = table.Column<int>(type: "int", nullable: true),
                    channel = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    to_address = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    subject = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    error = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_messages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_candidate_messages_candidates_candidate_id",
                        column: x => x.candidate_id,
                        principalTable: "candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "hiring_steps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    job_circular_id = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    step_type = table.Column<int>(type: "int", nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    pass_mark = table.Column<decimal>(type: "decimal(8,2)", nullable: true),
                    condition_note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hiring_steps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_hiring_steps_job_circulars_job_circular_id",
                        column: x => x.job_circular_id,
                        principalTable: "job_circulars",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "candidate_steps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    candidate_id = table.Column<int>(type: "int", nullable: false),
                    hiring_step_id = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    scheduled_at = table.Column<long>(type: "bigint", nullable: true),
                    venue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    interviewer = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    score = table.Column<decimal>(type: "decimal(8,2)", nullable: true),
                    remark = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    decided_by = table.Column<int>(type: "int", nullable: true),
                    decided_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_steps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_candidate_steps_candidates_candidate_id",
                        column: x => x.candidate_id,
                        principalTable: "candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_candidate_steps_hiring_steps_hiring_step_id",
                        column: x => x.hiring_step_id,
                        principalTable: "hiring_steps",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_candidate_messages_candidate_id",
                table: "candidate_messages",
                column: "candidate_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidate_steps_candidate_id_hiring_step_id",
                table: "candidate_steps",
                columns: new[] { "candidate_id", "hiring_step_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_candidate_steps_hiring_step_id",
                table: "candidate_steps",
                column: "hiring_step_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidate_steps_status_scheduled_at",
                table: "candidate_steps",
                columns: new[] { "status", "scheduled_at" });

            migrationBuilder.CreateIndex(
                name: "IX_hiring_steps_job_circular_id_sort_order",
                table: "hiring_steps",
                columns: new[] { "job_circular_id", "sort_order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "candidate_messages");

            migrationBuilder.DropTable(
                name: "candidate_steps");

            migrationBuilder.DropTable(
                name: "hiring_steps");
        }
    }
}
