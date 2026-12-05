using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Service;
using ProBix.Service.Access;
using System.Security.Claims;

namespace ProBix.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class LeaveBalanceController : ControllerBase
    {
        private readonly ILeaveBalanceService _balances;
        private readonly IMenuPermissionChecker _permissions;

        public LeaveBalanceController(ILeaveBalanceService balances, IMenuPermissionChecker permissions)
        {
            _balances = balances;
            _permissions = permissions;
        }

        // GET /api/LeaveBalance?userId=1            -> the current leave year
        // GET /api/LeaveBalance?userId=1&year=2025  -> a past (or future) leave year
        [HttpGet]
        [PermissionCheckedInCode("own balance, or another user's with leave approval")]
        public async Task<IActionResult> GetByUser([FromQuery] int userId, [FromQuery] int? year)
        {
            try
            {
                if (User.FindFirst(ClaimTypes.NameIdentifier)?.Value == null)
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                if (!await this.IsSelfOrHasAsync(userId, EPermissionType.Read, AccessKeys.LeaveApproval) && !await this.HasPermissionAsync(AccessKeys.LeaveOverview, EPermissionType.Write))
                    return this.Forbidden("You can only see your own leave balance.");

                var leaveYear = year ?? _balances.LeaveYearOf(DateTime.UtcNow);
                if (leaveYear is < 2000 or > 2100) return Ok(new { success = false, message = "Invalid year." });

                var items = await _balances.GetAsync(userId, leaveYear);
                var (start, end) = _balances.Period(leaveYear);

                // Roster leave carries its monthly picture so the cards and the request form can show what is usable now.
                var rosterLedger = items.Any(i => i.LeaveType.IsRoaster) ? await _balances.GetRosterLedgerAsync(userId, leaveYear) : null;

                var data = items.Select(i => new
                {
                    id = i.BalanceId,
                    userId,
                    leaveTypeId = i.LeaveTypeId,
                    allocated_leave_days = i.Allocated,
                    used_leave_days = i.Used,
                    remaining_leave_days = i.Remaining,
                    leaveType = i.LeaveType,
                    roster = i.LeaveType.IsRoaster && rosterLedger != null ? RosterSummary(rosterLedger) : null
                });

                // `year`, `period_start` and `period_end` tell the screen which leave year these balances belong to.
                return Ok(new { success = true, data, year = leaveYear, period_start = start, period_end = end.AddDays(-1) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // GET /api/LeaveBalance/details?userId=1&leaveTypeId=3[&year=2026]
        // Everything behind one balance card: how the balance is made up, each leave taken (with dates), and for roster leave
        // the duty days that earned it plus the month-by-month ledger (earned, carried in, used, expired, carried out).
        [HttpGet("details")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Details([FromQuery] int userId, [FromQuery] int leaveTypeId, [FromQuery] int? year)
        {
            try
            {
                var callerIdText = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(callerIdText, out var callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                // Own details, or HR / approvers looking at an employee.
                if (callerId != userId && !await _permissions.HasAsync(User, "leave_approval", EPermissionType.Read) && !await _permissions.HasAsync(User, "leave_overview", EPermissionType.Write))
                    return StatusCode(403, new { success = false, message = "You can only view your own leave details." });

                var leaveYear = year ?? _balances.LeaveYearOf(DateTime.UtcNow);
                if (leaveYear is < 2000 or > 2100) return Ok(new { success = false, message = "Invalid year." });

                var details = await _balances.GetDetailsAsync(userId, leaveTypeId, leaveYear);
                if (details == null) return Ok(new { success = false, message = "Leave type not found." });

                var (start, end) = _balances.Period(leaveYear);
                var lt = details.Item.LeaveType;

                var data = new
                {
                    year = leaveYear,
                    period_start = start,
                    period_end = end.AddDays(-1),
                    leave_type = new
                    {
                        id = lt.Id,
                        name = lt.Name,
                        description = lt.Description,
                        is_roster = lt.IsRoaster,
                        is_unpaid = lt.IsUnPaid,
                        max_days_allowed = lt.MaxDaysAllowed
                    },
                    allocated = details.Item.Allocated,
                    used = details.Item.Used,
                    remaining = details.Item.Remaining,
                    pending = details.PendingDays,
                    is_override = details.IsOverride,
                    leaves = details.Leaves.Select(l => new
                    {
                        id = l.Id,
                        start_date = l.StartMs,
                        end_date = l.EndMs,
                        days = l.Days,
                        status = l.Status,
                        is_partial_day = l.IsPartialDay,
                        partial_period = l.PartialPeriod,
                        reason = l.Reason,
                        requested_at = l.RequestedAt,
                        decided_at = l.DecidedAt,
                        note = l.Note
                    }),
                    roster = details.Roster == null ? null : new
                    {
                        rules = Rules(details.Roster),
                        total_earned = details.Roster.TotalEarned,
                        months = details.Roster.Months.Select(MonthShape),
                        duties = details.Roster.Duties.Select(d => new
                        {
                            date = d.Date,
                            year = d.Year,
                            month = d.Month,
                            clock_in = d.InMs,
                            clock_out = d.OutMs,
                            hours = d.Hours,
                            credit = d.Credit,
                            kind = d.Kind,
                            holiday_name = d.HolidayName,
                            in_carry_window = d.InCarryWindow
                        })
                    }
                };

                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        private static object Rules(RosterLedger l) => new
        {
            monthly_limit = l.Rules.MonthlyLimit,
            carry_last_week = l.Rules.CarryLastWeek,
            carry_days = l.Rules.CarryDays,
            half_day_hours = l.Rules.HalfDayHours,
            full_day_hours = l.Rules.FullDayHours
        };

        private static object MonthShape(RosterMonth m) => new
        {
            year = m.Year,
            month = m.Month,
            earned = m.Earned,
            carried_in = m.CarriedIn,
            used = m.Used,
            available = m.Available,
            expired = m.Expired,
            carried_out = m.CarriedOut,
            is_current = m.IsCurrent,
            is_past = m.IsPast
        };

        private static object RosterSummary(RosterLedger l)
        {
            var current = l.Months.FirstOrDefault(m => m.IsCurrent);
            return new
            {
                rules = Rules(l),
                usable_this_month = current?.Available ?? 0m,
                months = l.Months.Select(MonthShape)
            };
        }
    }
}
