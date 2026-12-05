using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Recruitment
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EHiringStepType
    {
        Test,
        Interview,
        Final,
        Other
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ECandidateStepStatus
    {
        Pending,
        Scheduled,
        Passed,
        Failed,
        Skipped
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EMessageChannel
    {
        Email,
        WhatsApp,
        Call
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EMessageStatus
    {
        /// Delivered to the mail server by the system.
        Sent,
        /// The system tried and failed (see error).
        Failed,
        /// Recorded by HR only (WhatsApp opened in the app, a phone call, an email sent from their own mail client).
        Logged
    }

    /// One stage of a job circular's hiring process (e.g. "Online test", "Technical interview", "MD interview").
    /// Every circular defines its own ordered list, so the process is fully dynamic.
    [Table("hiring_steps")]
    [Index(nameof(JobCircularId), nameof(SortOrder))]
    public class HiringStep : BaseEntity
    {
        [Column("job_circular_id")]
        [JsonPropertyName("job_circular_id")]
        public int JobCircularId { get; set; }

        [Required]
        [Column("name", TypeName = "nvarchar(255)")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("step_type")]
        [JsonPropertyName("step_type")]
        public EHiringStepType StepType { get; set; } = EHiringStepType.Interview;

        [Column("sort_order")]
        [JsonPropertyName("sort_order")]
        public int SortOrder { get; set; }

        /// Pass condition 1 (enforced): the score a candidate must reach to pass. Null = no score needed.
        [Column("pass_mark", TypeName = "decimal(8,2)")]
        [JsonPropertyName("pass_mark")]
        public decimal? PassMark { get; set; }

        /// Pass condition 2 (guidance shown to the evaluator), e.g. "Must pass the practical task".
        [Column("condition_note", TypeName = "nvarchar(1000)")]
        [JsonPropertyName("condition_note")]
        [MaxLength(1000)]
        public string? ConditionNote { get; set; }

        [ForeignKey(nameof(JobCircularId))]
        [JsonIgnore]
        public virtual JobCircular? JobCircular { get; set; }
    }

    /// A candidate's progress through one step. Created from the circular's steps when hiring starts.
    /// Scheduling (date, venue/link, interviewer) lives here — no separate schedule table.
    [Table("candidate_steps")]
    [Index(nameof(CandidateId), nameof(HiringStepId), IsUnique = true)]
    [Index(nameof(Status), nameof(ScheduledAt))]
    public class CandidateStep : BaseEntity
    {
        [Column("candidate_id")]
        [JsonPropertyName("candidate_id")]
        public int CandidateId { get; set; }

        [Column("hiring_step_id")]
        [JsonPropertyName("hiring_step_id")]
        public int HiringStepId { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public ECandidateStepStatus Status { get; set; } = ECandidateStepStatus.Pending;

        /// Unix milliseconds (a real instant, unlike date-only fields).
        [Column("scheduled_at")]
        [JsonPropertyName("scheduled_at")]
        public long? ScheduledAt { get; set; }

        /// Room, address or meeting link.
        [Column("venue", TypeName = "nvarchar(500)")]
        [JsonPropertyName("venue")]
        [MaxLength(500)]
        public string? Venue { get; set; }

        /// Free text so it can name external people or the MD, not only system users.
        [Column("interviewer", TypeName = "nvarchar(255)")]
        [JsonPropertyName("interviewer")]
        [MaxLength(255)]
        public string? Interviewer { get; set; }

        [Column("score", TypeName = "decimal(8,2)")]
        [JsonPropertyName("score")]
        public decimal? Score { get; set; }

        [Column("remark")]
        [JsonPropertyName("remark")]
        public string? Remark { get; set; }

        [Column("decided_by")]
        [JsonPropertyName("decided_by")]
        public int? DecidedBy { get; set; }

        [Column("decided_at")]
        [JsonPropertyName("decided_at")]
        public long? DecidedAt { get; set; }

        [ForeignKey(nameof(CandidateId))]
        [JsonIgnore]
        public virtual Candidate? Candidate { get; set; }

        [ForeignKey(nameof(HiringStepId))]
        [JsonIgnore]
        public virtual HiringStep? HiringStep { get; set; }
    }

    /// Log of every contact with a candidate (who was told what, through which channel).
    [Table("candidate_messages")]
    [Index(nameof(CandidateId))]
    public class CandidateMessage : BaseEntity
    {
        [Column("candidate_id")]
        [JsonPropertyName("candidate_id")]
        public int CandidateId { get; set; }

        /// Optional link to the step the message is about (no FK: the log outlives step changes).
        [Column("candidate_step_id")]
        [JsonPropertyName("candidate_step_id")]
        public int? CandidateStepId { get; set; }

        [Column("channel")]
        [JsonPropertyName("channel")]
        public EMessageChannel Channel { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public EMessageStatus Status { get; set; }

        [Column("to_address", TypeName = "nvarchar(255)")]
        [JsonPropertyName("to_address")]
        [MaxLength(255)]
        public string? ToAddress { get; set; }

        [Column("subject", TypeName = "nvarchar(500)")]
        [JsonPropertyName("subject")]
        [MaxLength(500)]
        public string? Subject { get; set; }

        [Column("body")]
        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [Column("error", TypeName = "nvarchar(1000)")]
        [JsonPropertyName("error")]
        [MaxLength(1000)]
        public string? Error { get; set; }

        [ForeignKey(nameof(CandidateId))]
        [JsonIgnore]
        public virtual Candidate? Candidate { get; set; }
    }
}
