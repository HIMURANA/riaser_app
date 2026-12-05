using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddInboxWebChannel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "channel",
                table: "whatsapp_conversation",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "visitor_phone",
                table: "whatsapp_conversation",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "visitor_token_hash",
                table: "whatsapp_conversation",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_whatsapp_conversation_visitor_token_hash",
                table: "whatsapp_conversation",
                column: "visitor_token_hash",
                unique: true,
                filter: "[visitor_token_hash] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_whatsapp_conversation_visitor_token_hash",
                table: "whatsapp_conversation");

            migrationBuilder.DropColumn(
                name: "channel",
                table: "whatsapp_conversation");

            migrationBuilder.DropColumn(
                name: "visitor_phone",
                table: "whatsapp_conversation");

            migrationBuilder.DropColumn(
                name: "visitor_token_hash",
                table: "whatsapp_conversation");
        }
    }
}
