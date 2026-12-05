using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddJobCirculars : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "job_circulars",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    slug = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false),
                    department_id = table.Column<int>(type: "int", nullable: true),
                    branch_id = table.Column<int>(type: "int", nullable: true),
                    location = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    employment_type = table.Column<int>(type: "int", nullable: false),
                    vacancy = table.Column<int>(type: "int", nullable: false),
                    experience_min = table.Column<int>(type: "int", nullable: true),
                    experience_max = table.Column<int>(type: "int", nullable: true),
                    salary_min = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    salary_max = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    is_salary_negotiable = table.Column<bool>(type: "bit", nullable: false),
                    education = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    skills = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    responsibilities = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    requirements = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    benefits = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    deadline = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    published_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_circulars", x => x.Id);
                    table.ForeignKey(
                        name: "FK_job_circulars_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_job_circulars_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_job_circulars_branch_id",
                table: "job_circulars",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_job_circulars_code",
                table: "job_circulars",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_job_circulars_department_id",
                table: "job_circulars",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_job_circulars_slug",
                table: "job_circulars",
                column: "slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "job_circulars");
        }
    }
}
