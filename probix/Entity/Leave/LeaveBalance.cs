using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace ProBix.Entity.Leave
{
    [Table("leave_balance")]
    [Index(nameof(UserId), nameof(Year))]
    public class LeaveBalance : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [Column("leave_type_id")]
        [JsonPropertyName("leaveTypeId")]
        public int LeaveTypeId { get; set; }

        /// The leave year this stored balance applies to (see ILeaveBalanceService). A stored balance never carries over:
        /// the next leave year starts again from the leave type default unless a balance is stored for that year.
        [Column("year")]
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [Column("allocated_leave_days")]
        [JsonPropertyName("allocated_leave_days")]
        public decimal AllocatedLeaveDays { get; set; }

        [Column("remaining_leave_days")]
        [JsonPropertyName("remaining_leave_days")]
        public decimal RemainingLeaveDays { get; set; }

        /* ================= Navigation Properties ================= */

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }

        [ForeignKey(nameof(LeaveTypeId))]
        public virtual LeaveType? LeaveType { get; set; }
    }
}
