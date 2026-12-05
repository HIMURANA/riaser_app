using ProBix.Entity.Recruitment;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Recruitment
{
    /// Create (PUT), update (PATCH, drafts only) and render-preview (POST render).
    public class LetterRequest
    {
        [JsonPropertyName("id")] public int? Id { get; set; }
        [JsonPropertyName("candidate_id")] public int CandidateId { get; set; }
        [JsonPropertyName("type")] public ELetterType Type { get; set; }

        [Required, MaxLength(255)]
        [JsonPropertyName("designation")] public string Designation { get; set; } = string.Empty;

        [MaxLength(255)] [JsonPropertyName("department")] public string? Department { get; set; }
        [Range(0, 1_000_000_000)] [JsonPropertyName("salary")] public decimal Salary { get; set; }
        /// Date-only, Unix ms at UTC midnight.
        [JsonPropertyName("joining_date")] public long? JoiningDate { get; set; }
        [JsonPropertyName("valid_until")] public long? ValidUntil { get; set; }
        /// Leave empty to use the default wording for the letter type.
        [JsonPropertyName("body")] public string? Body { get; set; }
        [MaxLength(255)] [JsonPropertyName("signatory_name")] public string? SignatoryName { get; set; }
        [MaxLength(255)] [JsonPropertyName("signatory_title")] public string? SignatoryTitle { get; set; }
    }

    public class LetterRespondRequest
    {
        /// Accepted or Declined.
        [JsonPropertyName("status")] public ELetterStatus Status { get; set; }
        [MaxLength(1000)] [JsonPropertyName("note")] public string? Note { get; set; }
    }

    public class LetterSendRequest
    {
        [JsonPropertyName("email")] public bool Email { get; set; }
        [JsonPropertyName("whatsapp")] public bool WhatsApp { get; set; }
    }

    public class LetterDto
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("candidate_id")] public int CandidateId { get; set; }
        [JsonPropertyName("candidate_name")] public string CandidateName { get; set; } = string.Empty;
        [JsonPropertyName("candidate_email")] public string? CandidateEmail { get; set; }
        [JsonPropertyName("candidate_phone")] public string? CandidatePhone { get; set; }
        [JsonPropertyName("job_circular_code")] public string? JobCircularCode { get; set; }
        [JsonPropertyName("type")] public ELetterType Type { get; set; }
        [JsonPropertyName("reference_no")] public string ReferenceNo { get; set; } = string.Empty;
        [JsonPropertyName("designation")] public string Designation { get; set; } = string.Empty;
        [JsonPropertyName("department")] public string? Department { get; set; }
        [JsonPropertyName("salary")] public decimal Salary { get; set; }
        [JsonPropertyName("joining_date")] public long? JoiningDate { get; set; }
        [JsonPropertyName("valid_until")] public long? ValidUntil { get; set; }
        [JsonPropertyName("body")] public string Body { get; set; } = string.Empty;
        [JsonPropertyName("signatory_name")] public string? SignatoryName { get; set; }
        [JsonPropertyName("signatory_title")] public string? SignatoryTitle { get; set; }
        [JsonPropertyName("status")] public ELetterStatus Status { get; set; }
        [JsonPropertyName("sent_at")] public long? SentAt { get; set; }
        [JsonPropertyName("responded_at")] public long? RespondedAt { get; set; }
        [JsonPropertyName("response_note")] public string? ResponseNote { get; set; }
        [JsonPropertyName("created_at")] public long CreatedAt { get; set; }
    }

    public class ReadyCandidateDto
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("email")] public string? Email { get; set; }
        [JsonPropertyName("phone")] public string? Phone { get; set; }
        [JsonPropertyName("job_circular_id")] public int? JobCircularId { get; set; }
        [JsonPropertyName("job_circular_code")] public string? JobCircularCode { get; set; }
        [JsonPropertyName("job_circular_title")] public string? JobCircularTitle { get; set; }
        [JsonPropertyName("department")] public string? Department { get; set; }
        [JsonPropertyName("expected_salary")] public decimal? ExpectedSalary { get; set; }
        [JsonPropertyName("current_position")] public string? CurrentPosition { get; set; }
        [JsonPropertyName("experience_years")] public decimal? ExperienceYears { get; set; }
    }
}
