using System.Text.Json.Serialization;

namespace ProBix.Model.TimeClock
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ERiskLevel
    {
        VeryGood,
        Good,
        Warning,
        Danger
    }

    /// <summary>
    /// One employee's monthly attendance summary joined with branch/department names and a
    /// derived attendance-rate/risk classification, for the Attendance Report screen.
    /// </summary>
    public class EmployeeAttendanceSummaryDto
    {
        public int UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? EmployeeId { get; set; }
        public string? BranchName { get; set; }
        public string? DepartmentName { get; set; }

        public int CalendarDays { get; set; }
        public int OffDays { get; set; }
        public int HolidayDays { get; set; }
        public int WorkingDays { get; set; }
        public decimal PresentDays { get; set; }
        public decimal PaidLeaveDays { get; set; }
        public decimal UnpaidLeaveDays { get; set; }
        /// <summary>PaidLeaveDays + UnpaidLeaveDays — total days on approved leave, regardless of pay. Never counted as absence.</summary>
        public decimal LeaveDays { get; set; }
        /// <summary>Days with no punch and no covering approved leave — true unexplained absence only.</summary>
        public decimal AbsentDays { get; set; }
        public int LateCount { get; set; }
        public decimal LateDeductionDays { get; set; }
        public int EarlyExitCount { get; set; }
        public int EarlyInCount { get; set; }
        public int LateExitCount { get; set; }

        /// <summary>(PresentDays + LeaveDays) / WorkingDays * 100, 100 when there are no working days.</summary>
        public decimal AttendanceRatePercent { get; set; }
        public ERiskLevel RiskLevel { get; set; }
    }
}
