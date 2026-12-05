using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddIClockRequestLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "iclock_request_log",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    endpoint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    method = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    query_string = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    remote_ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    body_preview = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_iclock_request_log", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "iclock_request_log");
        }
    }
}
