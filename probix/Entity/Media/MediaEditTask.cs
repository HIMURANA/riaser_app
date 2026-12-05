using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Media
{
    /// One editing job (photos or video) for a MediaRequest. Created when the PI code is assigned.
    [Table("media_edit_task")]
    public class MediaEditTask : BaseEntity
    {
        [Required]
        [Column("request_id")]
        public int RequestId { get; set; }

        [JsonIgnore]
        public virtual MediaRequest? Request { get; set; }

        [Required]
        [Column("kind")]
        public MediaEditKind Kind { get; set; }

        /// Null until an editor claims it (auto-filled when exactly one user holds the permission).
        [Column("assignee_id")]
        public int? AssigneeId { get; set; }

        public virtual User? Assignee { get; set; }

        [Column("est_start_at")]
        public long? EstStartAt { get; set; }

        [Column("est_complete_at")]
        public long? EstCompleteAt { get; set; }

        /// Server time when "Mark done" was pressed.
        [Column("completed_at")]
        public long? CompletedAt { get; set; }

        /// YouTube / Google Drive link of the edited output. Required for video tasks.
        [Column("output_link")]
        [MaxLength(1000)]
        public string? OutputLink { get; set; }

        [Required]
        [Column("status")]
        public MediaEditTaskStatus Status { get; set; } = MediaEditTaskStatus.Pending;

        [Column("remarks")]
        [MaxLength(1000)]
        public string? Remarks { get; set; }
    }
}
