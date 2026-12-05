using ProBix.Entity.Auth;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Media
{
    /// A product person's request to shoot pictures/videos of a property. Drives the whole
    /// shoot → PI code → editing → upload → onboard pipeline (see MediaWorkflowService).
    [Table("media_request")]
    public class MediaRequest : BaseEntity
    {
        [Required]
        [Column("product_id")]
        public int ProductId { get; set; }

        public virtual ProductBasicInfo? Product { get; set; }

        /// The "Picture & Video" follow-up kept in sync with this request (both directions).
        [Column("follow_up_id")]
        public int? FollowUpId { get; set; }

        public virtual ProductFollowUp? FollowUp { get; set; }

        [Required]
        [Column("requested_by")]
        public int RequestedBy { get; set; }

        public virtual User? Requester { get; set; }

        [Required]
        [Column("request_kind")]
        public MediaRequestKind Kind { get; set; } = MediaRequestKind.Shoot;

        [Required]
        [Column("priority")]
        public MediaPriority Priority { get; set; } = MediaPriority.Medium;

        [Required]
        [Column("shoot_type")]
        public MediaShootType ShootType { get; set; } = MediaShootType.Both;

        [Column("plan_note")]
        [MaxLength(2000)]
        public string? PlanNote { get; set; }

        [Required]
        [Column("preferred_date")]
        public long PreferredDate { get; set; }

        [Column("scheduled_date")]
        public long? ScheduledDate { get; set; }

        /// The shooter — any active holder of the "media_shoot_approval" permission (today: Tanvir).
        [Column("assignee_id")]
        public int? AssigneeId { get; set; }

        public virtual User? Assignee { get; set; }

        /// Date the shooter says the shoot happened (entered, not "now").
        [Column("shoot_done_at")]
        public long? ShootDoneAt { get; set; }

        /// Optional Drive folder of the raw footage, for the editors.
        [Column("raw_media_link")]
        [MaxLength(1000)]
        public string? RawMediaLink { get; set; }

        [Column("reshoot_count")]
        public int ReshootCount { get; set; }

        [Required]
        [Column("status")]
        public MediaRequestStatus Status { get; set; } = MediaRequestStatus.Requested;

        [Required]
        [Column("status_changed_at")]
        public long StatusChangedAt { get; set; }

        [Column("remarks")]
        [MaxLength(1000)]
        public string? Remarks { get; set; }

        public virtual ICollection<MediaRequestLog>? Logs { get; set; }
        public virtual ICollection<MediaEditTask>? EditTasks { get; set; }
        public virtual ICollection<AdCampaign>? Campaigns { get; set; }
    }
}
