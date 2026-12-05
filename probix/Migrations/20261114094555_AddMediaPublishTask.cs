using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaPublishTask : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "media_publish_task",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    edit_task_id = table.Column<int>(type: "int", nullable: true),
                    request_id = table.Column<int>(type: "int", nullable: true),
                    product_id = table.Column<int>(type: "int", nullable: true),
                    work_item_id = table.Column<int>(type: "int", nullable: true),
                    kind = table.Column<int>(type: "int", nullable: false),
                    title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    output_link = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    editor_id = table.Column<int>(type: "int", nullable: true),
                    edited_at = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    platforms = table.Column<int>(type: "int", nullable: false),
                    post_links = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    handled_by = table.Column<int>(type: "int", nullable: true),
                    handled_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_media_publish_task", x => x.Id);
                    table.ForeignKey(
                        name: "FK_media_publish_task_media_edit_task_edit_task_id",
                        column: x => x.edit_task_id,
                        principalTable: "media_edit_task",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_publish_task_media_work_items_work_item_id",
                        column: x => x.work_item_id,
                        principalTable: "media_work_items",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_publish_task_users_editor_id",
                        column: x => x.editor_id,
                        principalTable: "users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_media_publish_task_users_handled_by",
                        column: x => x.handled_by,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_edit_task_id",
                table: "media_publish_task",
                column: "edit_task_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_editor_id",
                table: "media_publish_task",
                column: "editor_id");

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_handled_by",
                table: "media_publish_task",
                column: "handled_by");

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_status_edited_at",
                table: "media_publish_task",
                columns: new[] { "status", "edited_at" });

            migrationBuilder.CreateIndex(
                name: "IX_media_publish_task_work_item_id",
                table: "media_publish_task",
                column: "work_item_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "media_publish_task");
        }
    }
}
