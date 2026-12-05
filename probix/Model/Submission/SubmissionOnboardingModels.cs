using System.Text.Json.Serialization;

namespace ProBix.Model.Submission
{
    /// Call center hands a qualified owner to a product person for onboarding.
    public class SubmissionOnboardingRequest
    {
        [JsonPropertyName("user_id")] public int UserId { get; set; }
        [JsonPropertyName("note")] public string? Note { get; set; }
    }
}
