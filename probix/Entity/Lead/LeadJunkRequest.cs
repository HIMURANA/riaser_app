using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Lead
{
    /// <summary>
    /// A seller asks to close a lead as junk. Sellers may not junk a lead themselves: the request goes to the person who
    /// assigned the lead (usually the call center agent), who gets an automatic call follow-up, calls the client and then
    /// approves the junk or reassigns the lead. While a request is pending the lead is view-only for the seller.
    /// </summary>
    [Table("lead_junk_requests")]
    public class LeadJunkRequest : BaseEntity
    {
        [Column("lead_id")]
        public int LeadId { get; set; }

        [ForeignKey("LeadId")]
        public virtual Lead? Lead { get; set; }

        /// <summary>The seller who asked.</summary>
        [Column("requested_by")]
        public int RequestedBy { get; set; }

        [Required]
        [Column("reason")]
        [MaxLength(1000)]
        public string Reason { get; set; } = string.Empty;

        /// <summary>Who decides: the creator of the lead's latest Assign/Transfer step at the time of the request.</summary>
        [Column("reviewer_id")]
        public int ReviewerId { get; set; }

        /// <summary>The reviewer's automatic call follow-up (lead_follow_up row).</summary>
        [Column("follow_up_id")]
        public int? FollowUpId { get; set; }

        [Column("status")]
        public ELeadJunkRequestStatus Status { get; set; } = ELeadJunkRequestStatus.Pending;

        [Column("decided_by")]
        public int? DecidedBy { get; set; }

        [Column("decided_at")]
        public long? DecidedAt { get; set; }

        /// <summary>The reviewer's call note.</summary>
        [Column("decision_note")]
        [MaxLength(1000)]
        public string? DecisionNote { get; set; }

        /// <summary>Set when the lead was reassigned instead of junked.</summary>
        [Column("reassigned_to")]
        public int? ReassignedTo { get; set; }
    }

    public enum ELeadJunkRequestStatus
    {
        Pending = 0,
        Approved = 1,
        Reassigned = 2
    }
}
