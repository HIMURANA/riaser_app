using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "service_requests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    preferred_time = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    property_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    property_title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    bank_id = table.Column<int>(type: "int", nullable: true),
                    bank_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    loan_amount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    monthly_income = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    profession = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    interior_slug = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    interior_title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    space_type = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    size_sqft = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    budget = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    lead_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    source = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_requests", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "service_requests");
        }
    }
}
