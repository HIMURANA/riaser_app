using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProBix.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaveBalanceYear : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_leave_balance_user_id",
                table: "leave_balance");

            migrationBuilder.AddColumn<int>(
                name: "year",
                table: "leave_balance",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Stored balances that already exist were written before leave years existed and applied "forever".
            // Pin each to the year it was created in, so it stops after that year like every other stored balance.
            // (created_at is Unix ms; a few rows written by hand may be in seconds — handled by the CASE.)
            migrationBuilder.Sql(
                @"UPDATE leave_balance
                  SET year = YEAR(DATEADD(SECOND, CAST(CASE WHEN created_at > 100000000000 THEN created_at / 1000 ELSE created_at END AS int), '1970-01-01'))
                  WHERE year = 0");

            migrationBuilder.CreateIndex(
                name: "IX_leave_balance_user_id_year",
                table: "leave_balance",
                columns: new[] { "user_id", "year" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_leave_balance_user_id_year",
                table: "leave_balance");

            migrationBuilder.DropColumn(
                name: "year",
                table: "leave_balance");

            migrationBuilder.CreateIndex(
                name: "IX_leave_balance_user_id",
                table: "leave_balance",
                column: "user_id");
        }
    }
}
