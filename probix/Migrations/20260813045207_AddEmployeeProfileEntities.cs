using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeProfileEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "education",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    level = table.Column<int>(type: "int", nullable: false),
                    board = table.Column<int>(type: "int", nullable: true),
                    major_or_group = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    institute_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    year_of_passing = table.Column<int>(type: "int", nullable: true),
                    result = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    certificate_attachment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    additional_achievement = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    additional_achievement_attachment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_education", x => x.Id);
                    table.ForeignKey(
                        name: "FK_education_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "job_experience",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    company_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    company_address = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    company_phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    designation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    joining_date = table.Column<long>(type: "bigint", nullable: true),
                    retirement_date = table.Column<long>(type: "bigint", nullable: true),
                    is_verified = table.Column<bool>(type: "bit", nullable: false),
                    verified_by = table.Column<int>(type: "int", nullable: true),
                    verified_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_experience", x => x.Id);
                    table.ForeignKey(
                        name: "FK_job_experience_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "personal_info",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    first_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    last_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    father_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    father_phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    father_nid = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    father_nid_attachment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    mother_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    mother_phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    mother_nid_attachment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    dob = table.Column<long>(type: "bigint", nullable: true),
                    local_guardian_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    local_guardian_phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    gender = table.Column<int>(type: "int", nullable: true),
                    religion = table.Column<int>(type: "int", nullable: true),
                    marital_status = table.Column<int>(type: "int", nullable: true),
                    national_id = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    primary_mobile = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    secondary_mobile = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    nid_attachment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    emergency_contact = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    blood_group = table.Column<int>(type: "int", nullable: true),
                    present_address = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    permanent_address = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personal_info", x => x.Id);
                    table.ForeignKey(
                        name: "FK_personal_info_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_education_user_id_created_at",
                table: "education",
                columns: new[] { "user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_job_experience_user_id_created_at",
                table: "job_experience",
                columns: new[] { "user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_personal_info_user_id",
                table: "personal_info",
                column: "user_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "education");

            migrationBuilder.DropTable(
                name: "job_experience");

            migrationBuilder.DropTable(
                name: "personal_info");
        }
    }
}
