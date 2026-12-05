using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Recruitment
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ECandidateSource
    {
        Manual,
        Website,
        Email
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ECandidateStatus
    {
        Applied,
        InProcess,
        Rejected,
        Offered,
        Joined
    }

    /// Whether AI CV extraction filled this candidate's profile.
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EAiParseStatus
    {
        NotRun,
        Parsed,
        Failed
    }

    /// A person who applied (or was added by HR) for a job circular. JobCircularId is null for
    /// applications that couldn't be matched to a circular (e.g. an email with no circular code) —
    /// HR assigns those by hand.
    [Table("candidates")]
    [Index(nameof(SourceMessageId), IsUnique = true)]
    [Index(nameof(Email))]
    [Index(nameof(PhoneKey))]
    public class Candidate : BaseEntity
    {
        [Column("job_circular_id")]
        [JsonPropertyName("job_circular_id")]
        public int? JobCircularId { get; set; }

        [Required]
        [Column("name", TypeName = "nvarchar(255)")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("email", TypeName = "varchar(255)")]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [Column("phone", TypeName = "varchar(50)")]
        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        /// Phone normalised to a Bangladeshi MSISDN (8801…) purely for duplicate detection.
        [Column("phone_key", TypeName = "varchar(20)")]
        [JsonIgnore]
        [MaxLength(20)]
        public string? PhoneKey { get; set; }

        [Column("source")]
        [JsonPropertyName("source")]
        public ECandidateSource Source { get; set; } = ECandidateSource.Manual;

        /// Email Message-ID of the application mail — makes email intake idempotent (a retried webhook
        /// or re-polled mailbox never creates the same candidate twice).
        [Column("source_message_id", TypeName = "varchar(300)")]
        [JsonIgnore]
        [MaxLength(300)]
        public string? SourceMessageId { get; set; }

        /// Stored file name inside private storage (GUID + extension). CVs hold personal data, so they
        /// are never exposed through the public /uploads folder — only through the permission-checked CV endpoint.
        [Column("cv_file", TypeName = "varchar(200)")]
        [JsonPropertyName("cv_file")]
        [MaxLength(200)]
        public string? CvFile { get; set; }

        [Column("cv_original_name", TypeName = "nvarchar(255)")]
        [JsonPropertyName("cv_original_name")]
        [MaxLength(255)]
        public string? CvOriginalName { get; set; }

        [Column("current_company", TypeName = "nvarchar(255)")]
        [JsonPropertyName("current_company")]
        [MaxLength(255)]
        public string? CurrentCompany { get; set; }

        [Column("current_position", TypeName = "nvarchar(255)")]
        [JsonPropertyName("current_position")]
        [MaxLength(255)]
        public string? CurrentPosition { get; set; }

        [Column("experience_years", TypeName = "decimal(4,1)")]
        [JsonPropertyName("experience_years")]
        public decimal? ExperienceYears { get; set; }

        [Column("current_salary", TypeName = "decimal(18,2)")]
        [JsonPropertyName("current_salary")]
        public decimal? CurrentSalary { get; set; }

        [Column("expected_salary", TypeName = "decimal(18,2)")]
        [JsonPropertyName("expected_salary")]
        public decimal? ExpectedSalary { get; set; }

        [Column("education", TypeName = "nvarchar(1000)")]
        [JsonPropertyName("education")]
        [MaxLength(1000)]
        public string? Education { get; set; }

        /// Comma-separated skill tags.
        [Column("skills", TypeName = "nvarchar(1000)")]
        [JsonPropertyName("skills")]
        [MaxLength(1000)]
        public string? Skills { get; set; }

        [Column("address", TypeName = "nvarchar(500)")]
        [JsonPropertyName("address")]
        [MaxLength(500)]
        public string? Address { get; set; }

        /// Short professional summary (AI-written from the CV, editable).
        [Column("summary")]
        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        [Column("cover_letter")]
        [JsonPropertyName("cover_letter")]
        public string? CoverLetter { get; set; }

        /// The Probix user created when this candidate joined (set by the employee onboarding). No FK: a user can be deleted without touching hiring history.
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int? UserId { get; set; }

        /// Internal HR notes — never shown to the candidate.
        [Column("notes")]
        [JsonPropertyName("notes")]
        public string? Notes { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public ECandidateStatus Status { get; set; } = ECandidateStatus.Applied;

        [Column("ai_status")]
        [JsonPropertyName("ai_status")]
        public EAiParseStatus AiStatus { get; set; } = EAiParseStatus.NotRun;

        [ForeignKey(nameof(JobCircularId))]
        [JsonIgnore]
        public virtual JobCircular? JobCircular { get; set; }
    }
}
