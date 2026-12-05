using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.TimeClock
{
    public enum EManualPunchRequestType
    {
        PreClockIn = 1,
        ClockIn = 2,
        ClockOut = 3,
        BreakIn = 4,
        BreakOut = 5
    }

    public enum EPunchRequestStatus
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3,
        Cancelled = 4
    }

    [Table("manual_punch_request")]
    public class ManualPunchRequest : BaseEntity
    {
        [Column("user_id")]
        public int UserId { get; set; }

        [Column("request_type")]
        public EManualPunchRequestType RequestType { get; set; }

        [Column("status")]
        public EPunchRequestStatus Status { get; set; }

        [Column("request_time")]
        public long RequestTime { get; set; }

        [Column("latitude", TypeName = "decimal(9,6)")]
        public decimal? Latitude { get; set; }

        [Column("longitude", TypeName = "decimal(9,6)")]
        public decimal? Longitude { get; set; }

        [Column("ip_address")]
        [MaxLength(255)]
        public string? IpAddress { get; set; }

        [Column("note")]
        public string? Note { get; set; }

        [Column("approved_by")]
        public int? ApprovedBy { get; set; }

        [Column("approved_at")]
        public long? ApprovedAt { get; set; }

        [Column("rejected_by")]
        public int? RejectedBy { get; set; }

        [Column("rejected_at")]
        public long? RejectedAt { get; set; }

        // Navigation Properties
        [ForeignKey("UserId")]
        public virtual User? User { get; set; }

        [ForeignKey("ApprovedBy")]
        public virtual User? ApprovedByUser { get; set; }

        [ForeignKey("RejectedBy")]
        public virtual User? RejectedByUser { get; set; }
    }
}
