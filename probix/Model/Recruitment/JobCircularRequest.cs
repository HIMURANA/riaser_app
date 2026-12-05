using ProBix.Entity.Recruitment;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Recruitment
{
    /// Used for both create (PUT) and update (PATCH). Update is a full replace of the editable
    /// fields rather than the usual null-means-skip partial update, so optional fields (deadline,
    /// salary…) can be cleared from the edit form.
    public class JobCircularRequest
    {
        [JsonPropertyName("id")]
        public int? Id { get; set; }

        [Required]
        [MaxLength(255)]
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("department_id")]
        public int? DepartmentId { get; set; }

        [JsonPropertyName("branch_id")]
        public int? BranchId { get; set; }

        [MaxLength(255)]
        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("employment_type")]
        public EEmploymentType EmploymentType { get; set; } = EEmploymentType.FullTime;

        [Range(1, 10000)]
        [JsonPropertyName("vacancy")]
        public int Vacancy { get; set; } = 1;

        [Range(0, 60)]
        [JsonPropertyName("experience_min")]
        public int? ExperienceMin { get; set; }

        [Range(0, 60)]
        [JsonPropertyName("experience_max")]
        public int? ExperienceMax { get; set; }

        [Range(0, 1_000_000_000)]
        [JsonPropertyName("salary_min")]
        public decimal? SalaryMin { get; set; }

        [Range(0, 1_000_000_000)]
        [JsonPropertyName("salary_max")]
        public decimal? SalaryMax { get; set; }

        [JsonPropertyName("is_salary_negotiable")]
        public bool IsSalaryNegotiable { get; set; }

        [MaxLength(500)]
        [JsonPropertyName("education")]
        public string? Education { get; set; }

        [MaxLength(1000)]
        [JsonPropertyName("skills")]
        public string? Skills { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("responsibilities")]
        public string? Responsibilities { get; set; }

        [JsonPropertyName("requirements")]
        public string? Requirements { get; set; }

        [JsonPropertyName("benefits")]
        public string? Benefits { get; set; }

        [JsonPropertyName("deadline")]
        public long? Deadline { get; set; }
    }

    public class JobCircularStatusRequest
    {
        [JsonPropertyName("status")]
        public EJobCircularStatus Status { get; set; }
    }

    /// Read model returned by the list/detail endpoints: the circular plus resolved lookup names.
    public class JobCircularDto
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("code")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("slug")] public string Slug { get; set; } = string.Empty;
        [JsonPropertyName("department_id")] public int? DepartmentId { get; set; }
        [JsonPropertyName("department_name")] public string? DepartmentName { get; set; }
        [JsonPropertyName("branch_id")] public int? BranchId { get; set; }
        [JsonPropertyName("branch_name")] public string? BranchName { get; set; }
        [JsonPropertyName("location")] public string? Location { get; set; }
        [JsonPropertyName("employment_type")] public EEmploymentType EmploymentType { get; set; }
        [JsonPropertyName("vacancy")] public int Vacancy { get; set; }
        [JsonPropertyName("experience_min")] public int? ExperienceMin { get; set; }
        [JsonPropertyName("experience_max")] public int? ExperienceMax { get; set; }
        [JsonPropertyName("salary_min")] public decimal? SalaryMin { get; set; }
        [JsonPropertyName("salary_max")] public decimal? SalaryMax { get; set; }
        [JsonPropertyName("is_salary_negotiable")] public bool IsSalaryNegotiable { get; set; }
        [JsonPropertyName("education")] public string? Education { get; set; }
        [JsonPropertyName("skills")] public string? Skills { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("responsibilities")] public string? Responsibilities { get; set; }
        [JsonPropertyName("requirements")] public string? Requirements { get; set; }
        [JsonPropertyName("benefits")] public string? Benefits { get; set; }
        [JsonPropertyName("deadline")] public long? Deadline { get; set; }
        [JsonPropertyName("status")] public EJobCircularStatus Status { get; set; }
        [JsonPropertyName("published_at")] public long? PublishedAt { get; set; }
        [JsonPropertyName("candidate_count")] public int CandidateCount { get; set; }
        [JsonPropertyName("created_at")] public long CreatedAt { get; set; }
        [JsonPropertyName("updated_at")] public long? UpdatedAt { get; set; }
    }
}
