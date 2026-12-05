using ProBix.Entity.Recruitment;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Recruitment
{
    /// Create (PUT) and update (PATCH) body. Update replaces all editable fields, so empty values clear them.
    public class CandidateRequest
    {
        [JsonPropertyName("id")] public int? Id { get; set; }
        [JsonPropertyName("job_circular_id")] public int? JobCircularId { get; set; }

        [Required, MaxLength(255)]
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;

        [MaxLength(255)] [JsonPropertyName("email")] public string? Email { get; set; }
        [MaxLength(50)] [JsonPropertyName("phone")] public string? Phone { get; set; }
        [MaxLength(255)] [JsonPropertyName("current_company")] public string? CurrentCompany { get; set; }
        [MaxLength(255)] [JsonPropertyName("current_position")] public string? CurrentPosition { get; set; }
        [Range(0, 60)] [JsonPropertyName("experience_years")] public decimal? ExperienceYears { get; set; }
        [Range(0, 1_000_000_000)] [JsonPropertyName("current_salary")] public decimal? CurrentSalary { get; set; }
        [Range(0, 1_000_000_000)] [JsonPropertyName("expected_salary")] public decimal? ExpectedSalary { get; set; }
        [MaxLength(1000)] [JsonPropertyName("education")] public string? Education { get; set; }
        [MaxLength(1000)] [JsonPropertyName("skills")] public string? Skills { get; set; }
        [MaxLength(500)] [JsonPropertyName("address")] public string? Address { get; set; }
        [JsonPropertyName("summary")] public string? Summary { get; set; }
        [JsonPropertyName("cover_letter")] public string? CoverLetter { get; set; }
        [JsonPropertyName("notes")] public string? Notes { get; set; }

        // Create only: the CV stored by POST Candidate/cv/extract (ignored on update — use POST {id}/cv).
        [JsonPropertyName("cv_file")] public string? CvFile { get; set; }
        [JsonPropertyName("cv_original_name")] public string? CvOriginalName { get; set; }
        [JsonPropertyName("ai_status")] public EAiParseStatus? AiStatus { get; set; }
    }

    public class CandidateStatusRequest
    {
        [JsonPropertyName("status")] public ECandidateStatus Status { get; set; }
    }

    public class CandidateDto
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("job_circular_id")] public int? JobCircularId { get; set; }
        [JsonPropertyName("job_circular_code")] public string? JobCircularCode { get; set; }
        [JsonPropertyName("job_circular_title")] public string? JobCircularTitle { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("email")] public string? Email { get; set; }
        [JsonPropertyName("phone")] public string? Phone { get; set; }
        [JsonPropertyName("source")] public ECandidateSource Source { get; set; }
        [JsonPropertyName("has_cv")] public bool HasCv { get; set; }
        [JsonPropertyName("cv_original_name")] public string? CvOriginalName { get; set; }
        [JsonPropertyName("current_company")] public string? CurrentCompany { get; set; }
        [JsonPropertyName("current_position")] public string? CurrentPosition { get; set; }
        [JsonPropertyName("experience_years")] public decimal? ExperienceYears { get; set; }
        [JsonPropertyName("current_salary")] public decimal? CurrentSalary { get; set; }
        [JsonPropertyName("expected_salary")] public decimal? ExpectedSalary { get; set; }
        [JsonPropertyName("education")] public string? Education { get; set; }
        [JsonPropertyName("skills")] public string? Skills { get; set; }
        [JsonPropertyName("address")] public string? Address { get; set; }
        [JsonPropertyName("summary")] public string? Summary { get; set; }
        [JsonPropertyName("cover_letter")] public string? CoverLetter { get; set; }
        [JsonPropertyName("notes")] public string? Notes { get; set; }
        [JsonPropertyName("status")] public ECandidateStatus Status { get; set; }
        [JsonPropertyName("ai_status")] public EAiParseStatus AiStatus { get; set; }
        [JsonPropertyName("user_id")] public int? UserId { get; set; }
        [JsonPropertyName("created_at")] public long CreatedAt { get; set; }
        [JsonPropertyName("updated_at")] public long? UpdatedAt { get; set; }
    }

    /// Body of POST api/recruitment/intake/email — provider-neutral so Postmark/Mailgun/SES/n8n/a
    /// mailbox poller can all map their payload onto it.
    public class EmailIntakeRequest
    {
        [JsonPropertyName("message_id")] public string? MessageId { get; set; }
        [JsonPropertyName("from_email")] public string? FromEmail { get; set; }
        [JsonPropertyName("from_name")] public string? FromName { get; set; }
        [JsonPropertyName("to")] public string? To { get; set; }
        [JsonPropertyName("subject")] public string? Subject { get; set; }
        [JsonPropertyName("text")] public string? Text { get; set; }
        [JsonPropertyName("attachments")] public List<EmailAttachment>? Attachments { get; set; }
    }

    public class EmailAttachment
    {
        [JsonPropertyName("filename")] public string? FileName { get; set; }
        [JsonPropertyName("content_type")] public string? ContentType { get; set; }
        [JsonPropertyName("content_base64")] public string? ContentBase64 { get; set; }
    }
}
