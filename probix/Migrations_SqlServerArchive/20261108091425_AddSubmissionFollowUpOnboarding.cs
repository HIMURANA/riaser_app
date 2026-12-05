using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddSubmissionFollowUpOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "contact_count",
                table: "property_submissions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "first_contact_at",
                table: "property_submissions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "last_contact_at",
                table: "property_submissions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "onboarding_assigned_at",
                table: "property_submissions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "onboarding_assigned_by",
                table: "property_submissions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "onboarding_assignee_id",
                table: "property_submissions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "onboarding_note",
                table: "property_submissions",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "overdue_notified",
                table: "property_submissions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_onboarding_assignee_id",
                table: "property_submissions",
                column: "onboarding_assignee_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_submissions_status_next_action_at",
                table: "property_submissions",
                columns: new[] { "status", "next_action_at" });

            migrationBuilder.AddForeignKey(
                name: "FK_property_submissions_users_onboarding_assignee_id",
                table: "property_submissions",
                column: "onboarding_assignee_id",
                principalTable: "users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_property_submissions_users_onboarding_assignee_id",
                table: "property_submissions");

            migrationBuilder.DropIndex(
                name: "IX_property_submissions_onboarding_assignee_id",
                table: "property_submissions");

            migrationBuilder.DropIndex(
                name: "IX_property_submissions_status_next_action_at",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "contact_count",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "first_contact_at",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "last_contact_at",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "onboarding_assigned_at",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "onboarding_assigned_by",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "onboarding_assignee_id",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "onboarding_note",
                table: "property_submissions");

            migrationBuilder.DropColumn(
                name: "overdue_notified",
                table: "property_submissions");
        }
    }
}
