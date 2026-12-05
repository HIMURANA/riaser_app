using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddAdQueries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "query_follow_up_hours",
                table: "time_clock_settings",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "query_assignee_id",
                table: "ad_campaign",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ad_queries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    meta_leadgen_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    meta_ad_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    meta_form_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ad_campaign_id = table.Column<int>(type: "int", nullable: true),
                    product_id = table.Column<int>(type: "int", nullable: true),
                    client_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    form_answers = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    received_at = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    stage = table.Column<int>(type: "int", nullable: true),
                    assignee_id = table.Column<int>(type: "int", nullable: true),
                    assigned_at = table.Column<long>(type: "bigint", nullable: true),
                    due_at = table.Column<long>(type: "bigint", nullable: true),
                    overdue_notified = table.Column<bool>(type: "bit", nullable: false),
                    first_contact_at = table.Column<long>(type: "bigint", nullable: true),
                    last_contact_at = table.Column<long>(type: "bigint", nullable: true),
                    contact_count = table.Column<int>(type: "int", nullable: false),
                    lead_id = table.Column<int>(type: "int", nullable: true),
                    sales_person_id = table.Column<int>(type: "int", nullable: true),
                    closed_at = table.Column<long>(type: "bigint", nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ad_queries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ad_queries_ad_campaign_ad_campaign_id",
                        column: x => x.ad_campaign_id,
                        principalTable: "ad_campaign",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ad_query_activities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    query_id = table.Column<int>(type: "int", nullable: false),
                    kind = table.Column<int>(type: "int", nullable: false),
                    note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    next_follow_up_at = table.Column<long>(type: "bigint", nullable: true),
                    assignee_id = table.Column<int>(type: "int", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ad_query_activities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ad_query_activities_ad_queries_query_id",
                        column: x => x.query_id,
                        principalTable: "ad_queries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_ad_campaign_id",
                table: "ad_queries",
                column: "ad_campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_assignee_id_status",
                table: "ad_queries",
                columns: new[] { "assignee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_meta_leadgen_id",
                table: "ad_queries",
                column: "meta_leadgen_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ad_queries_status_due_at",
                table: "ad_queries",
                columns: new[] { "status", "due_at" });

            migrationBuilder.CreateIndex(
                name: "IX_ad_query_activities_query_id",
                table: "ad_query_activities",
                column: "query_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ad_query_activities");

            migrationBuilder.DropTable(
                name: "ad_queries");

            migrationBuilder.DropColumn(
                name: "query_follow_up_hours",
                table: "time_clock_settings");

            migrationBuilder.DropColumn(
                name: "query_assignee_id",
                table: "ad_campaign");
        }
    }
}
