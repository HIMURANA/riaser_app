using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddCandidates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "candidates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    job_circular_id = table.Column<int>(type: "int", nullable: true),
                    name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    phone = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true),
                    phone_key = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    source = table.Column<int>(type: "int", nullable: false),
                    source_message_id = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    cv_file = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    cv_original_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    current_company = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    current_position = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    experience_years = table.Column<decimal>(type: "decimal(4,1)", nullable: true),
                    current_salary = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    expected_salary = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    education = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    skills = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    summary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    cover_letter = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    ai_status = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_candidates_job_circulars_job_circular_id",
                        column: x => x.job_circular_id,
                        principalTable: "job_circulars",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_candidates_email",
                table: "candidates",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "IX_candidates_job_circular_id",
                table: "candidates",
                column: "job_circular_id");

            migrationBuilder.CreateIndex(
                name: "IX_candidates_phone_key",
                table: "candidates",
                column: "phone_key");

            migrationBuilder.CreateIndex(
                name: "IX_candidates_source_message_id",
                table: "candidates",
                column: "source_message_id",
                unique: true,
                filter: "[source_message_id] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "candidates");
        }
    }
}
