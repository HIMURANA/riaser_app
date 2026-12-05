using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Media
{
    public enum MediaPublishStatus
    {
        Pending = 1,
        Posted = 2,
        /// SEO decided this edit needs no post.
        Skipped = 3,
    }

    /// Where an edited photo set / video was posted. Stored as a bit mask: append only, never renumber.
    [Flags]
    public enum MediaPublishPlatform
    {
        None = 0,
        Facebook = 1,
        Instagram = 2,
        YouTube = 4,
        TikTok = 8,
        LinkedIn = 16,
        Website = 32,
    }

    /// One finished edit that SEO has to post on social media (or skip). Created automatically when an editor finishes a
    /// shoot request's photo / video edit task, or when a planned Photo edit / Video edit on the media calendar is marked
    /// done. Exactly one of EditTaskId / WorkItemId is set. Posting never blocks the shoot request's own lifecycle.
    [Table("media_publish_task")]
    public class MediaPublishTask : BaseEntity
    {
        [Column("edit_task_id")]
        public int? EditTaskId { get; set; }

        public virtual MediaEditTask? EditTask { get; set; }

        /// The shoot request of EditTaskId (kept here so lists need no extra join).
        [Column("request_id")]
        public int? RequestId { get; set; }

        [Column("product_id")]
        public int? ProductId { get; set; }

        [Column("work_item_id")]
        public int? WorkItemId { get; set; }

        public virtual MediaWorkItem? WorkItem { get; set; }

        [Required]
        [Column("kind")]
        public MediaEditKind Kind { get; set; }

        /// What to post, as it read when the edit was finished: "PI 745 · House 5, Road 3, Block G" or the work title.
        [Required]
        [Column("title")]
        [MaxLength(300)]
        public string Title { get; set; } = string.Empty;

        /// YouTube / Drive link of the edited output, when the editor gave one.
        [Column("output_link")]
        [MaxLength(1000)]
        public string? OutputLink { get; set; }

        [Column("editor_id")]
        public int? EditorId { get; set; }

        public virtual User? Editor { get; set; }

        [Column("edited_at")]
        public long EditedAt { get; set; }

        [Required]
        [Column("status")]
        public MediaPublishStatus Status { get; set; } = MediaPublishStatus.Pending;

        [Column("platforms")]
        public MediaPublishPlatform Platforms { get; set; }

        /// JSON object: platform value -> post URL, e.g. {"1":"https://facebook.com/...","4":"https://youtu.be/..."}.
        [Column("post_links")]
        [MaxLength(4000)]
        public string? PostLinks { get; set; }

        /// A note when posted, or the reason when skipped.
        [Column("note")]
        [MaxLength(500)]
        public string? Note { get; set; }

        [Column("handled_by")]
        public int? HandledBy { get; set; }

        public virtual User? Handler { get; set; }

        [Column("handled_at")]
        public long? HandledAt { get; set; }
    }
}
