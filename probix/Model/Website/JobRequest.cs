using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class JobRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("location")]
        [MaxLength(255)]
        public string? Location { get; set; }

        [JsonPropertyName("department")]
        [MaxLength(255)]
        public string? Department { get; set; }

        [JsonPropertyName("job_type")]
        [MaxLength(100)]
        public string? JobType { get; set; }

        [JsonPropertyName("vacancy")]
        public int Vacancy { get; set; } = 1;

        [JsonPropertyName("deadline")]
        [MaxLength(100)]
        public string? Deadline { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("requirements_en")]
        public string? RequirementsEn { get; set; }

        [JsonPropertyName("requirements_bn")]
        public string? RequirementsBn { get; set; }

        [JsonPropertyName("salary_range")]
        [MaxLength(255)]
        public string? SalaryRange { get; set; }

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class JobUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("location")]
        [MaxLength(255)]
        public string? Location { get; set; }

        [JsonPropertyName("department")]
        [MaxLength(255)]
        public string? Department { get; set; }

        [JsonPropertyName("job_type")]
        [MaxLength(100)]
        public string? JobType { get; set; }

        [JsonPropertyName("vacancy")]
        public int? Vacancy { get; set; }

        [JsonPropertyName("deadline")]
        [MaxLength(100)]
        public string? Deadline { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("requirements_en")]
        public string? RequirementsEn { get; set; }

        [JsonPropertyName("requirements_bn")]
        public string? RequirementsBn { get; set; }

        [JsonPropertyName("salary_range")]
        [MaxLength(255)]
        public string? SalaryRange { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
