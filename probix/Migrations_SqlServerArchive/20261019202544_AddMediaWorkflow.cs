using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "media_request_id",
                table: "product_follow_up",
                type: "int",
                nullable: true);

            // PI codes become unique and nvarchar(50): trim stray spaces (e.g. " PI 659") and turn blanks into NULL first.
            // Audit 2026-10-20: 52 codes, max length 7, no duplicates. If this index fails on deploy, re-run the duplicate audit.
            migrationBuilder.Sql(@"
                UPDATE product_basic_info SET property_id = LTRIM(RTRIM(property_id))
                WHERE property_id IS NOT NULL AND property_id <> LTRIM(RTRIM(property_id));
                UPDATE product_basic_info SET property_id = NULL WHERE property_id = '';");

            migrationBuilder.AlterColumn<string>(
                name: "property_id",
                table: "product_basic_info",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ad_campaign_id",
                table: "leads",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meta_ad_id",
                table: "leads",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "meta_leadgen_id",
                table: "leads",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "media_request",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    product_id = table.Column<int>(type: "int", nullable: false),
                    follow_up_id = table.Column<int>(type: "int", nullable: true),
                    requested_by = table.Column<int>(type: "int", nullable: false),
                    priority = table.Column<int>(type: "int", nullable: false),
                    shoot_type = table.Column<int>(type: "int", nullable: false),
                    plan_note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    preferred_date = table.Column<long>(type: "bigint", nullable: false),
                    scheduled_date = table.Column<long>(type: "bigint", nullable: true),
                    assignee_id = table.Column<int>(type: "int", nullable: true),
                    shoot_done_at = table.Column<long>(type: "bigint", nullable: true),
                    raw_media_link = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    reshoot_count = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    status_changed_at = table.Column<long>(type: "bigint", nullable: false),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_request", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_request_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_request_product_follow_up_follow_up_id",
                        column: x => x.follow_up_id,
                        principalTable: "product_follow_up",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_request_users_assignee_id",
                        column: x => x.assignee_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_request_users_requested_by",
                        column: x => x.requested_by,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ad_campaign",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    request_id = table.Column<int>(type: "int", nullable: false),
                    product_id = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    platform = table.Column<int>(type: "int", nullable: false),
                    objective = table.Column<int>(type: "int", nullable: false),
                    budget_type = table.Column<int>(type: "int", nullable: false),
                    budget_amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    planned_start_at = table.Column<long>(type: "bigint", nullable: true),
                    planned_end_at = table.Column<long>(type: "bigint", nullable: true),
                    audience_locations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    age_min = table.Column<int>(type: "int", nullable: true),
                    age_max = table.Column<int>(type: "int", nullable: true),
                    gender = table.Column<int>(type: "int", nullable: false),
                    audience_interests = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    audience_note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    primary_text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    headline = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    cta = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    image_ids = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    video_link = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    lead_form_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    publish_mode = table.Column<int>(type: "int", nullable: true),
                    meta_campaign_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    meta_adset_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    meta_creative_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    meta_ad_id = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    meta_effective_status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    last_error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    published_at = table.Column<long>(type: "bigint", nullable: true),
                    published_by = table.Column<int>(type: "int", nullable: true),
                    last_synced_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ad_campaign", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ad_campaign_media_request_request_id",
                        column: x => x.request_id,
                        principalTable: "media_request",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ad_campaign_product_basic_info_product_id",
                        column: x => x.product_id,
                        principalTable: "product_basic_info",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "media_edit_task",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    request_id = table.Column<int>(type: "int", nullable: false),
                    kind = table.Column<int>(type: "int", nullable: false),
                    assignee_id = table.Column<int>(type: "int", nullable: true),
                    est_start_at = table.Column<long>(type: "bigint", nullable: true),
                    est_complete_at = table.Column<long>(type: "bigint", nullable: true),
                    completed_at = table.Column<long>(type: "bigint", nullable: true),
                    output_link = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_edit_task", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_edit_task_media_request_request_id",
                        column: x => x.request_id,
                        principalTable: "media_request",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_media_edit_task_users_assignee_id",
                        column: x => x.assignee_id,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "media_request_log",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    request_id = table.Column<int>(type: "int", nullable: false),
                    from_status = table.Column<int>(type: "int", nullable: true),
                    to_status = table.Column<int>(type: "int", nullable: false),
                    old_date = table.Column<long>(type: "bigint", nullable: true),
                    new_date = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_request_log", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_request_log_media_request_request_id",
                        column: x => x.request_id,
                        principalTable: "media_request",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ad_performance_daily",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    campaign_id = table.Column<int>(type: "int", nullable: false),
                    date = table.Column<int>(type: "int", nullable: false),
                    impressions = table.Column<long>(type: "bigint", nullable: false),
                    reach = table.Column<long>(type: "bigint", nullable: false),
                    clicks = table.Column<long>(type: "bigint", nullable: false),
                    ctr = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    spend = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    leads = table.Column<int>(type: "int", nullable: false),
                    cost_per_lead = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    raw_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ad_performance_daily", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ad_performance_daily_ad_campaign_campaign_id",
                        column: x => x.campaign_id,
                        principalTable: "ad_campaign",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_product_basic_info_property_id",
                table: "product_basic_info",
                column: "property_id",
                unique: true,
                filter: "[property_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_leads_ad_campaign_id",
                table: "leads",
                column: "ad_campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_leads_meta_leadgen_id",
                table: "leads",
                column: "meta_leadgen_id",
                unique: true,
                filter: "[meta_leadgen_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ad_campaign_meta_ad_id",
                table: "ad_campaign",
                column: "meta_ad_id",
                unique: true,
                filter: "[meta_ad_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ad_campaign_product_id",
                table: "ad_campaign",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_ad_campaign_request_id",
                table: "ad_campaign",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "IX_ad_campaign_status",
                table: "ad_campaign",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_ad_performance_daily_campaign_id_date",
                table: "ad_performance_daily",
                columns: new[] { "campaign_id", "date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_media_edit_task_assignee_id_status",
                table: "media_edit_task",
                columns: new[] { "assignee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_media_edit_task_request_id_kind",
                table: "media_edit_task",
                columns: new[] { "request_id", "kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_media_request_assignee_id",
                table: "media_request",
                column: "assignee_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_follow_up_id",
                table: "media_request",
                column: "follow_up_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_product_id_open",
                table: "media_request",
                column: "product_id",
                unique: true,
                filter: "[status] <> 8 AND [status] <> 90 AND [status] <> 91");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_requested_by",
                table: "media_request",
                column: "requested_by");

            migrationBuilder.CreateIndex(
                name: "IX_media_request_status_scheduled_date",
                table: "media_request",
                columns: new[] { "status", "scheduled_date" });

            migrationBuilder.CreateIndex(
                name: "IX_media_request_log_request_id_created_at",
                table: "media_request_log",
                columns: new[] { "request_id", "created_at" });

            migrationBuilder.AddForeignKey(
                name: "FK_leads_ad_campaign_ad_campaign_id",
                table: "leads",
                column: "ad_campaign_id",
                principalTable: "ad_campaign",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_leads_ad_campaign_ad_campaign_id",
                table: "leads");

            migrationBuilder.DropTable(
                name: "ad_performance_daily");

            migrationBuilder.DropTable(
                name: "media_edit_task");

            migrationBuilder.DropTable(
                name: "media_request_log");

            migrationBuilder.DropTable(
                name: "ad_campaign");

            migrationBuilder.DropTable(
                name: "media_request");

            migrationBuilder.DropIndex(
                name: "IX_product_basic_info_property_id",
                table: "product_basic_info");

            migrationBuilder.DropIndex(
                name: "IX_leads_ad_campaign_id",
                table: "leads");

            migrationBuilder.DropIndex(
                name: "IX_leads_meta_leadgen_id",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "media_request_id",
                table: "product_follow_up");

            migrationBuilder.DropColumn(
                name: "ad_campaign_id",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "meta_ad_id",
                table: "leads");

            migrationBuilder.DropColumn(
                name: "meta_leadgen_id",
                table: "leads");

            migrationBuilder.AlterColumn<string>(
                name: "property_id",
                table: "product_basic_info",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);
        }
    }
}
