using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class addEntityForTimeClock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "time_clock",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    pre_clock_time = table.Column<long>(type: "bigint", nullable: true),
                    clock_start_time = table.Column<long>(type: "bigint", nullable: true),
                    clock_end_time = table.Column<long>(type: "bigint", nullable: true),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    clockin_request_ip = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    clockout_request_ip = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    clockin_location = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    clockout_location = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    clockin_latitude = table.Column<long>(type: "bigint", nullable: true),
                    clockin_longitude = table.Column<long>(type: "bigint", nullable: true),
                    clockout_latitude = table.Column<long>(type: "bigint", nullable: true),
                    clockout_longitude = table.Column<long>(type: "bigint", nullable: true),
                    total_clock_duration = table.Column<int>(type: "int", nullable: true),
                    total_break_duration = table.Column<int>(type: "int", nullable: true),
                    total_break_taken = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_clock", x => x.Id);
                    table.ForeignKey(
                        name: "FK_time_clock_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "time_clock_event",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    break_start_time = table.Column<long>(type: "bigint", nullable: true),
                    break_end_time = table.Column<long>(type: "bigint", nullable: true),
                    total_break_duration = table.Column<int>(type: "int", nullable: true),
                    note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    time_clock_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_time_clock_event", x => x.Id);
                    table.ForeignKey(
                        name: "FK_time_clock_event_time_clock_time_clock_id",
                        column: x => x.time_clock_id,
                        principalTable: "time_clock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_time_clock_user_id",
                table: "time_clock",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_time_clock_event_time_clock_id",
                table: "time_clock_event",
                column: "time_clock_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "time_clock_event");

            migrationBuilder.DropTable(
                name: "time_clock");
        }
    }
}
