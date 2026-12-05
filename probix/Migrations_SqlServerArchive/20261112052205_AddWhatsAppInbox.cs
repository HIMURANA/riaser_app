using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddWhatsAppInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "whatsapp_conversation",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    wa_id = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    profile_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    last_message_at = table.Column<long>(type: "bigint", nullable: false),
                    last_inbound_at = table.Column<long>(type: "bigint", nullable: true),
                    last_message_preview = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    unread_count = table.Column<int>(type: "int", nullable: false),
                    bot_paused_until = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_conversation", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "whatsapp_message",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    conversation_id = table.Column<int>(type: "int", nullable: false),
                    wa_message_id = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    direction = table.Column<int>(type: "int", nullable: false),
                    sender = table.Column<int>(type: "int", nullable: false),
                    body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    status = table.Column<int>(type: "int", nullable: false),
                    error_text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    staff_user_id = table.Column<int>(type: "int", nullable: true),
                    sent_at = table.Column<long>(type: "bigint", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: false),
                    updated_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatsapp_message", x => x.Id);
                    table.ForeignKey(
                        name: "FK_whatsapp_message_whatsapp_conversation_conversation_id",
                        column: x => x.conversation_id,
                        principalTable: "whatsapp_conversation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_conversation_last_message_at",
                table: "whatsapp_conversation",
                column: "last_message_at");

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_conversation_wa_id",
                table: "whatsapp_conversation",
                column: "wa_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_message_conversation_id_sent_at",
                table: "whatsapp_message",
                columns: new[] { "conversation_id", "sent_at" });

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_message_wa_message_id",
                table: "whatsapp_message",
                column: "wa_message_id",
                unique: true,
                filter: "[wa_message_id] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "whatsapp_message");

            migrationBuilder.DropTable(
                name: "whatsapp_conversation");
        }
    }
}
