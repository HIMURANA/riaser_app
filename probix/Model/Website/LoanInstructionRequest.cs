using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Singleton content block — title/image/status/serial_no exist on the entity for consistency
    // with other Website entities, but the public page only surfaces description_en/description_bn.
    public class LoanInstructionRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = "Apply Loan Instruction";

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [Required]
        [JsonPropertyName("description_en")]
        public string DescriptionEn { get; set; } = string.Empty;

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("image")]
        [MaxLength(500)]
        public string? Image { get; set; }
    }
}
