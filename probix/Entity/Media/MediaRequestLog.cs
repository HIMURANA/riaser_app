using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Media
{
    /// Audit trail of a MediaRequest: every status change, reschedule and re-shoot. CreatedBy/CreatedAt say who and when.
    [Table("media_request_log")]
    public class MediaRequestLog : BaseEntity
    {
        [Required]
        [Column("request_id")]
        public int RequestId { get; set; }

        [JsonIgnore]
        public virtual MediaRequest? Request { get; set; }

        [Column("from_status")]
        public MediaRequestStatus? FromStatus { get; set; }

        [Required]
        [Column("to_status")]
        public MediaRequestStatus ToStatus { get; set; }

        [Column("old_date")]
        public long? OldDate { get; set; }

        [Column("new_date")]
        public long? NewDate { get; set; }

        [Column("reason")]
        [MaxLength(1000)]
        public string? Reason { get; set; }

        [Column("note")]
        [MaxLength(1000)]
        public string? Note { get; set; }
    }
}
