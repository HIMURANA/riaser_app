using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddCandidateLetters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "candidate_letters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    candidate_id = table.Column<int>(type: "int", nullable: false),
                    type = table.Column<int>(type: "int", nullable: false),
                    reference_no = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    designation = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    department = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    salary = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    joining_date = table.Column<long>(type: "bigint", nullable: true),
                    valid_until = table.Column<long>(type: "bigint", nullable: true),
                    body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    signatory_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    signatory_title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    sent_at = table.Column<long>(type: "bigint", nullable: true),
                    responded_at = table.Column<long>(type: "bigint", nullable: true),
                    response_note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_letters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_candidate_letters_candidates_candidate_id",
                        column: x => x.candidate_id,
                        principalTable: "candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_candidate_letters_candidate_id_type",
                table: "candidate_letters",
                columns: new[] { "candidate_id", "type" });

            migrationBuilder.CreateIndex(
                name: "IX_candidate_letters_reference_no",
                table: "candidate_letters",
                column: "reference_no",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "candidate_letters");
        }
    }
}
