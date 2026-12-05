using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Media
{
    /// Work planned straight on the media calendar that no product person asked for: a branding video shoot, an
    /// editor's own project, etc. Property requests keep using MediaRequest / MediaEditTask.
    /// What a planned piece of work is. 1-3 follow the media permissions; 4 and up are everyday team work any marketing
    /// member plans for themselves (the Media Calendar permission).
    public enum MediaWorkKind
    {
        Shoot = 1,
        PhotoEdit = 2,
        VideoEdit = 3,
        /// Static designs, campaign creatives, thumbnails, brochures, branding, educational / awareness posts.
        Design = 4,
        /// Scripts, captions, copy, content planning.
        Content = 5,
        /// Posting and replying: Facebook groups, Bikroy, page messages and comments.
        Social = 6,
        /// Meta / Google ads, SEO, analytics and reports.
        Ads = 7,
        /// Live sessions.
        Live = 8,
        /// Marketing plans, content calendars, brand guidelines.
        Planning = 9,
        /// Calls, lead follow-up, product entry and onboarding, client visits, meetings, events, PR.
        Coordination = 10,
        Other = 11,
    }

    public enum MediaWorkStatus
    {
        Planned = 1,
        InProgress = 2,
        Done = 3,
        Cancelled = 4,
    }

    [Table("media_work_items")]
    public class MediaWorkItem : BaseEntity
    {
        [Required]
        [Column("title")]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Column("description")]
        [MaxLength(2000)]
        public string? Description { get; set; }

        [Required]
        [Column("kind")]
        public MediaWorkKind Kind { get; set; }

        [Column("start_at")]
        public long StartAt { get; set; }

        [Column("end_at")]
        public long? EndAt { get; set; }

        [Column("assignee_id")]
        public int? AssigneeId { get; set; }

        public virtual User? Assignee { get; set; }

        [Required]
        [Column("status")]
        public MediaWorkStatus Status { get; set; } = MediaWorkStatus.Planned;

        [Column("completed_at")]
        public long? CompletedAt { get; set; }

        /// How many things the plan covers (10 designs, 4 lives...).
        [Column("quantity")]
        public int? Quantity { get; set; }

        // ── Filled in when the work is marked done ───────────────────────────────

        /// The property the finished photo edit / video edit / design is about. Empty for branding and other work
        /// that is not about one property.
        [Column("product_id")]
        public int? ProductId { get; set; }

        /// Drive (or YouTube) link of the finished photo edit / video edit / design. SEO posts from it.
        [Column("output_link")]
        [MaxLength(1000)]
        public string? OutputLink { get; set; }

        /// Optional remark written when marking the work done. Any kind of work.
        [Column("done_note")]
        [MaxLength(1000)]
        public string? DoneNote { get; set; }
    }
}
