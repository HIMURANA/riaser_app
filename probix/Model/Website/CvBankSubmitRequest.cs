using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Public (anonymous) CV submission — deliberately excludes Status/Id/audit fields
    // that a raw entity binding would otherwise expose to mass-assignment.
    public class CvBankSubmitRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [JsonPropertyName("cv_file_url")]
        [MaxLength(500)]
        public string? CvFileUrl { get; set; }

        [JsonPropertyName("cover_letter")]
        public string? CoverLetter { get; set; }

        [JsonPropertyName("applied_position")]
        [MaxLength(255)]
        public string? AppliedPosition { get; set; }
    }
}
