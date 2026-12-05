using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("jobs")]
    public class Job : BaseEntity
    {
        [Required]
        [Column("title_en")]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = string.Empty;

        [Column("title_bn")]
        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [Column("slug")]
        [JsonPropertyName("slug")]
        [MaxLength(255)]
        public string? Slug { get; set; }

        [Column("location")]
        [JsonPropertyName("location")]
        [MaxLength(255)]
        public string? Location { get; set; }

        [Column("department")]
        [JsonPropertyName("department")]
        [MaxLength(255)]
        public string? Department { get; set; }

        [Column("job_type")]
        [JsonPropertyName("job_type")]
        [MaxLength(100)]
        public string? JobType { get; set; }

        [Column("vacancy")]
        [JsonPropertyName("vacancy")]
        public int Vacancy { get; set; } = 1;

        [Column("deadline")]
        [JsonPropertyName("deadline")]
        [MaxLength(100)]
        public string? Deadline { get; set; }

        [Column("description_en")]
        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [Column("description_bn")]
        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [Column("requirements_en")]
        [JsonPropertyName("requirements_en")]
        public string? RequirementsEn { get; set; }

        [Column("requirements_bn")]
        [JsonPropertyName("requirements_bn")]
        public string? RequirementsBn { get; set; }

        [Column("salary_range")]
        [JsonPropertyName("salary_range")]
        [MaxLength(255)]
        public string? SalaryRange { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
