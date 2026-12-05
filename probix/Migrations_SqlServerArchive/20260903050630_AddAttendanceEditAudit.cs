using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceEditAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_manually_edited",
                table: "time_clock",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "time_clock_edit_log",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    time_clock_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    old_clock_start_time = table.Column<long>(type: "bigint", nullable: true),
                    new_clock_start_time = table.Column<long>(type: "bigint", nullable: true),
                    old_clock_end_time = table.Column<long>(type: "bigint", nullable: true),
                    new_clock_end_time = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_clock_edit_log", x => x.Id);
                    table.ForeignKey(
                        name: "FK_time_clock_edit_log_time_clock_time_clock_id",
                        column: x => x.time_clock_id,
                        principalTable: "time_clock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_time_clock_edit_log_time_clock_id",
                table: "time_clock_edit_log",
                column: "time_clock_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "time_clock_edit_log");

            migrationBuilder.DropColumn(
                name: "is_manually_edited",
                table: "time_clock");
        }
    }
}
