using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProBix.Data;

#nullable disable

namespace ProBix.Migrations
{
    /// Roster leave monthly rules: expiry at month end, optional carry of the last week into the next month.
    /// Both switches start OFF so existing behaviour is unchanged until HR turns them on in Time Clock Settings.
    [DbContext(typeof(AppDbContext))]
    [Migration("20261011120000_AddRosterMonthlyRules")]
    public partial class AddRosterMonthlyRules : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "roster_monthly_limit", table: "time_clock_settings", type: "bit", nullable: true);
            migrationBuilder.AddColumn<bool>(name: "roster_carry_last_week", table: "time_clock_settings", type: "bit", nullable: true);
            migrationBuilder.AddColumn<int>(name: "roster_carry_days", table: "time_clock_settings", type: "int", nullable: true);
            migrationBuilder.Sql("UPDATE time_clock_settings SET roster_monthly_limit = 0, roster_carry_last_week = 0, roster_carry_days = 7");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "roster_monthly_limit", table: "time_clock_settings");
            migrationBuilder.DropColumn(name: "roster_carry_last_week", table: "time_clock_settings");
            migrationBuilder.DropColumn(name: "roster_carry_days", table: "time_clock_settings");
        }
    }
}