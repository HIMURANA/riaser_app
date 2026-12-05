using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class OurTeamRequest
    {
        [Required]
        [JsonPropertyName("name_en")]
        [MaxLength(255)]
        public string NameEn { get; set; } = string.Empty;

        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string? NameBn { get; set; }

        [JsonPropertyName("designation_en")]
        [MaxLength(255)]
        public string? DesignationEn { get; set; }

        [JsonPropertyName("designation_bn")]
        [MaxLength(255)]
        public string? DesignationBn { get; set; }

        [JsonPropertyName("department")]
        [MaxLength(255)]
        public string? Department { get; set; }

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [JsonPropertyName("facebook_url")]
        [MaxLength(500)]
        public string? FacebookUrl { get; set; }

        [JsonPropertyName("linkedin_url")]
        [MaxLength(500)]
        public string? LinkedinUrl { get; set; }

        [JsonPropertyName("sort_order")]
        public int SortOrder { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class OurTeamUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("name_en")]
        [MaxLength(255)]
        public string? NameEn { get; set; }

        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string? NameBn { get; set; }

        [JsonPropertyName("designation_en")]
        [MaxLength(255)]
        public string? DesignationEn { get; set; }

        [JsonPropertyName("designation_bn")]
        [MaxLength(255)]
        public string? DesignationBn { get; set; }

        [JsonPropertyName("department")]
        [MaxLength(255)]
        public string? Department { get; set; }

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [JsonPropertyName("facebook_url")]
        [MaxLength(500)]
        public string? FacebookUrl { get; set; }

        [JsonPropertyName("linkedin_url")]
        [MaxLength(500)]
        public string? LinkedinUrl { get; set; }

        [JsonPropertyName("sort_order")]
        public int? SortOrder { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
