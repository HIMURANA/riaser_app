using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProBix.Data;

#nullable disable

namespace ProBix.Migrations
{
    /// Adds the configurable roster-leave credit thresholds to time_clock_settings.
    /// Existing rows get the hours the business uses today (4h = half day, 6h = full day).
    [DbContext(typeof(AppDbContext))]
    [Migration("20261011060000_AddRosterCreditSettings")]
    public partial class AddRosterCreditSettings : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(name: "roster_half_day_min_hours", table: "time_clock_settings", type: "decimal(4,2)", nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "roster_full_day_min_hours", table: "time_clock_settings", type: "decimal(4,2)", nullable: true);
            migrationBuilder.Sql("UPDATE time_clock_settings SET roster_half_day_min_hours = 4, roster_full_day_min_hours = 6");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "roster_half_day_min_hours", table: "time_clock_settings");
            migrationBuilder.DropColumn(name: "roster_full_day_min_hours", table: "time_clock_settings");
        }
    }
}
