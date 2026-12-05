using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Recruitment
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EEmailIntakeOutcome
    {
        /// A candidate was created.
        Imported,
        /// The applicant already exists (same circular), nothing created.
        Duplicate,
        /// Looked at and deliberately ignored (not an application, a reply, automated mail…).
        Skipped,
        /// Looked like an application but couldn't be turned into a candidate (e.g. no usable contact details).
        Failed
    }

    /// One row per mailbox message the IMAP intake has already decided about. This is what makes polling safe:
    /// a message is never examined (and never sent to AI) twice, even if it stays in the inbox for weeks.
    [Table("email_intake_log")]
    [Index(nameof(MessageId), IsUnique = true)]
    public class EmailIntakeLog : BaseEntity
    {
        [Required]
        [Column("message_id", TypeName = "varchar(300)")]
        [JsonIgnore]
        [MaxLength(300)]
        public string MessageId { get; set; } = string.Empty;

        [Column("from_email", TypeName = "varchar(255)")]
        [JsonPropertyName("from_email")]
        [MaxLength(255)]
        public string? FromEmail { get; set; }

        [Column("subject", TypeName = "nvarchar(500)")]
        [JsonPropertyName("subject")]
        [MaxLength(500)]
        public string? Subject { get; set; }

        [Column("outcome")]
        [JsonPropertyName("outcome")]
        public EEmailIntakeOutcome Outcome { get; set; }

        [Column("detail", TypeName = "nvarchar(1000)")]
        [JsonPropertyName("detail")]
        [MaxLength(1000)]
        public string? Detail { get; set; }

        /// The candidate created or matched (no FK: the log outlives candidates).
        [Column("candidate_id")]
        [JsonPropertyName("candidate_id")]
        public int? CandidateId { get; set; }
    }
}
