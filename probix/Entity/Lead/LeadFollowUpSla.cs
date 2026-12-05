using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Lead
{
    /// <summary>
    /// One row per lead assignment: the seller must follow up before <see cref="DueAt"/>
    /// (counted in office time only). Kept permanently as the audit log for the missed
    /// follow-up report — a missed row is never deleted, it just takes the lead off the
    /// seller's panel.
    /// </summary>
    [Table("lead_follow_up_sla")]
    public class LeadFollowUpSla : BaseEntity
    {
        [Column("lead_id")]
        public int LeadId { get; set; }

        /// <summary>The Assign/Transfer <see cref="LeadActivity"/> this deadline belongs to.</summary>
        [Column("lead_activity_id")]
        public int? LeadActivityId { get; set; }

        [Column("assigned_to")]
        public int AssignedTo { get; set; }

        [Column("assigned_at")]
        public long AssignedAt { get; set; }

        /// <summary>Deadline, Unix ms, already adjusted for office hours / off days / holidays.</summary>
        [Column("due_at")]
        public long DueAt { get; set; }

        /// <summary>Allowed office minutes at the time of assignment (setting snapshot).</summary>
        [Column("limit_minutes")]
        public int LimitMinutes { get; set; }

        [Column("status")]
        public ELeadFollowUpSlaStatus Status { get; set; } = ELeadFollowUpSlaStatus.Pending;

        [Column("followed_up_at")]
        public long? FollowedUpAt { get; set; }

        /// <summary>Office minutes between assignment and first follow-up.</summary>
        [Column("response_minutes")]
        public int? ResponseMinutes { get; set; }

        /// <summary>Built from lead history rather than tracked live.</summary>
        [Column("is_backfilled")]
        public bool IsBackfilled { get; set; }

        /// <summary>The missed-at timestamp set when the SLA was first flagged as Missed.</summary>
        [Column("missed_at")]
        public long? MissedAt { get; set; }

        [ForeignKey("LeadId")]
        public virtual Lead? Lead { get; set; }
    }

    public enum ELeadFollowUpSlaStatus
    {
        Pending = 0,
        FollowedUp = 1,
        Missed = 2,
        /// <summary>Lead was re-assigned/transferred before the deadline — counts for nobody.</summary>
        Superseded = 3,
        /// <summary>Deadline missed on an assignment made before the SLA existed: reported, but the lead is not removed from the seller.</summary>
        MissedHistorical = 4
    }
}
