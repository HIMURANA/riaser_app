using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Employee
{
    [Table("resignation")]
    public class Resignation : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        /// The date the employee is requesting/agreed to leave on. Unix ms. Becomes the employee's
        /// User.LastWorkingDate once this request is approved.
        [Column("last_working_date")]
        [JsonPropertyName("last_working_date")]
        public long LastWorkingDate { get; set; }

        [Required]
        [Column("reason")]
        [JsonPropertyName("reason")]
        public string Reason { get; set; } = string.Empty;

        [Column("status")]
        [JsonPropertyName("status")]
        public EResignationStatus Status { get; set; } = EResignationStatus.Pending;

        [Column("reviewed_by")]
        [JsonPropertyName("reviewed_by")]
        public int? ReviewedBy { get; set; }

        [Column("reviewed_at")]
        [JsonPropertyName("reviewed_at")]
        public long? ReviewedAt { get; set; }

        [Column("review_note")]
        [JsonPropertyName("review_note")]
        public string? ReviewNote { get; set; }

        // ReviewedBy intentionally has no FK/navigation — same convention as Leave's
        // ApprovedBy/RejectedBy — to avoid a second cascade path to "users" alongside UserId.
        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EResignationStatus
    {
        Pending,
        Approved,
        Rejected,
        Cancelled
    }
}
