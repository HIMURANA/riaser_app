using ProBix.Entity.Recruitment;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Recruitment
{
    /// Create (PUT) and update (PATCH) a hiring step. Update replaces all editable fields.
    public class HiringStepRequest
    {
        [JsonPropertyName("id")] public int? Id { get; set; }
        [JsonPropertyName("job_circular_id")] public int JobCircularId { get; set; }

        [Required, MaxLength(255)]
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;

        [JsonPropertyName("step_type")] public EHiringStepType StepType { get; set; } = EHiringStepType.Interview;
        [Range(0, 100000)] [JsonPropertyName("pass_mark")] public decimal? PassMark { get; set; }
        [MaxLength(1000)] [JsonPropertyName("condition_note")] public string? ConditionNote { get; set; }
    }

    public class ReorderStepsRequest
    {
        [JsonPropertyName("job_circular_id")] public int JobCircularId { get; set; }
        [JsonPropertyName("ordered_ids")] public List<int> OrderedIds { get; set; } = new();
    }

    public class ScheduleStepRequest
    {
        [JsonPropertyName("scheduled_at")] public long? ScheduledAt { get; set; }
        [MaxLength(500)] [JsonPropertyName("venue")] public string? Venue { get; set; }
        [MaxLength(255)] [JsonPropertyName("interviewer")] public string? Interviewer { get; set; }
    }

    public class StepResultRequest
    {
        /// "Passed" or "Failed". Omit to let the pass mark decide from the score.
        [JsonPropertyName("outcome")] public ECandidateStepStatus? Outcome { get; set; }
        [Range(0, 100000)] [JsonPropertyName("score")] public decimal? Score { get; set; }
        [JsonPropertyName("remark")] public string? Remark { get; set; }
    }

    public class SendMessageRequest
    {
        [JsonPropertyName("channel")] public EMessageChannel Channel { get; set; }
        [JsonPropertyName("candidate_step_id")] public int? CandidateStepId { get; set; }
        [MaxLength(500)] [JsonPropertyName("subject")] public string? Subject { get; set; }
        [JsonPropertyName("body")] public string? Body { get; set; }
        /// Email only: true = the system sends it; false = HR sent it themselves and is just recording it.
        [JsonPropertyName("send")] public bool Send { get; set; }
        /// WhatsApp only: name of an approved recruitment template to send through the Cloud API (see GET api/RecruitmentWhatsApp/templates).
        [JsonPropertyName("whatsapp_template")] public string? WhatsAppTemplate { get; set; }
        /// WhatsApp template values by name (step_name, date, time, venue…). candidate_name and job_title are always filled by the server.
        [JsonPropertyName("variables")] public Dictionary<string, string>? Variables { get; set; }
    }

    public class CandidateStepDto
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("candidate_id")] public int CandidateId { get; set; }
        [JsonPropertyName("hiring_step_id")] public int HiringStepId { get; set; }
        [JsonPropertyName("step_name")] public string StepName { get; set; } = string.Empty;
        [JsonPropertyName("step_type")] public EHiringStepType StepType { get; set; }
        [JsonPropertyName("sort_order")] public int SortOrder { get; set; }
        [JsonPropertyName("pass_mark")] public decimal? PassMark { get; set; }
        [JsonPropertyName("condition_note")] public string? ConditionNote { get; set; }
        [JsonPropertyName("status")] public ECandidateStepStatus Status { get; set; }
        [JsonPropertyName("scheduled_at")] public long? ScheduledAt { get; set; }
        [JsonPropertyName("venue")] public string? Venue { get; set; }
        [JsonPropertyName("interviewer")] public string? Interviewer { get; set; }
        [JsonPropertyName("score")] public decimal? Score { get; set; }
        [JsonPropertyName("remark")] public string? Remark { get; set; }
        [JsonPropertyName("decided_at")] public long? DecidedAt { get; set; }
    }

    public class ScheduleItemDto
    {
        [JsonPropertyName("candidate_step_id")] public int CandidateStepId { get; set; }
        [JsonPropertyName("candidate_id")] public int CandidateId { get; set; }
        [JsonPropertyName("candidate_name")] public string CandidateName { get; set; } = string.Empty;
        [JsonPropertyName("candidate_phone")] public string? CandidatePhone { get; set; }
        [JsonPropertyName("job_circular_code")] public string? JobCircularCode { get; set; }
        [JsonPropertyName("job_circular_title")] public string? JobCircularTitle { get; set; }
        [JsonPropertyName("step_name")] public string StepName { get; set; } = string.Empty;
        [JsonPropertyName("step_type")] public EHiringStepType StepType { get; set; }
        [JsonPropertyName("scheduled_at")] public long ScheduledAt { get; set; }
        [JsonPropertyName("venue")] public string? Venue { get; set; }
        [JsonPropertyName("interviewer")] public string? Interviewer { get; set; }
    }
}
