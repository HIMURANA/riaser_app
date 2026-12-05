using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaveReviewResponseFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_review_rejected",
                table: "leave",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "review_note",
                table: "leave",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "review_responded_at",
                table: "leave",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "review_responded_by",
                table: "leave",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_review_rejected",
                table: "leave");

            migrationBuilder.DropColumn(
                name: "review_note",
                table: "leave");

            migrationBuilder.DropColumn(
                name: "review_responded_at",
                table: "leave");

            migrationBuilder.DropColumn(
                name: "review_responded_by",
                table: "leave");
        }
    }
}
