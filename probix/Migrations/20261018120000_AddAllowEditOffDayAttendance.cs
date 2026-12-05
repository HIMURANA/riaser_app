using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ProBix.Data;

#nullable disable

namespace ProBix.Migrations
{
    /// Time Clock setting: may HR correct punch-in/out on weekly off days and holidays? Starts OFF, so those days stay locked
    /// (the behaviour before this migration) until HR turns it on in Time Clock Settings.
    [DbContext(typeof(AppDbContext))]
    [Migration("20261018120000_AddAllowEditOffDayAttendance")]
    public partial class AddAllowEditOffDayAttendance : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "allow_edit_off_day_attendance", table: "time_clock_settings", type: "bit", nullable: true);
            migrationBuilder.Sql("UPDATE time_clock_settings SET allow_edit_off_day_attendance = 0");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "allow_edit_off_day_attendance", table: "time_clock_settings");
        }
    }
}
