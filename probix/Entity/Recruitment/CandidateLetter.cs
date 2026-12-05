using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Recruitment
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ELetterType
    {
        Offer,
        Appointment
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ELetterStatus
    {
        Draft,
        Sent,
        Accepted,
        Declined,
        Withdrawn
    }

    /// An offer letter or appointment letter issued to a candidate. The text is stored (not regenerated),
    /// so what was sent is exactly what the PDF shows later. The PDF itself is rendered on demand from this row.
    [Table("candidate_letters")]
    [Index(nameof(ReferenceNo), IsUnique = true)]
    [Index(nameof(CandidateId), nameof(Type))]
    public class CandidateLetter : BaseEntity
    {
        [Column("candidate_id")]
        [JsonPropertyName("candidate_id")]
        public int CandidateId { get; set; }

        [Column("type")]
        [JsonPropertyName("type")]
        public ELetterType Type { get; set; }

        /// OL-2026-001 (offers) / AL-2026-001 (appointments).
        [Required]
        [Column("reference_no", TypeName = "varchar(30)")]
        [JsonPropertyName("reference_no")]
        [MaxLength(30)]
        public string ReferenceNo { get; set; } = string.Empty;

        [Required]
        [Column("designation", TypeName = "nvarchar(255)")]
        [JsonPropertyName("designation")]
        [MaxLength(255)]
        public string Designation { get; set; } = string.Empty;

        [Column("department", TypeName = "nvarchar(255)")]
        [JsonPropertyName("department")]
        [MaxLength(255)]
        public string? Department { get; set; }

        /// Gross monthly salary (BDT).
        [Column("salary", TypeName = "decimal(18,2)")]
        [JsonPropertyName("salary")]
        public decimal Salary { get; set; }

        /// Date-only values, Unix ms at UTC midnight (same convention as holidays / circular deadlines).
        [Column("joining_date")]
        [JsonPropertyName("joining_date")]
        public long? JoiningDate { get; set; }

        [Column("valid_until")]
        [JsonPropertyName("valid_until")]
        public long? ValidUntil { get; set; }

        [Column("body")]
        [JsonPropertyName("body")]
        public string Body { get; set; } = string.Empty;

        [Column("signatory_name", TypeName = "nvarchar(255)")]
        [JsonPropertyName("signatory_name")]
        [MaxLength(255)]
        public string? SignatoryName { get; set; }

        [Column("signatory_title", TypeName = "nvarchar(255)")]
        [JsonPropertyName("signatory_title")]
        [MaxLength(255)]
        public string? SignatoryTitle { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public ELetterStatus Status { get; set; } = ELetterStatus.Draft;

        [Column("sent_at")]
        [JsonPropertyName("sent_at")]
        public long? SentAt { get; set; }

        [Column("responded_at")]
        [JsonPropertyName("responded_at")]
        public long? RespondedAt { get; set; }

        [Column("response_note", TypeName = "nvarchar(1000)")]
        [JsonPropertyName("response_note")]
        [MaxLength(1000)]
        public string? ResponseNote { get; set; }

        [ForeignKey(nameof(CandidateId))]
        [JsonIgnore]
        public virtual Candidate? Candidate { get; set; }
    }
}
