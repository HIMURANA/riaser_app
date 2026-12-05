using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Master;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Recruitment
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EEmploymentType
    {
        FullTime,
        PartTime,
        Contract,
        Internship,
        Remote
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EJobCircularStatus
    {
        Draft,
        Published,
        Closed
    }

    /// A recruitment job circular. HR's source of truth for hiring — the public website will read
    /// published rows from here later (Slug is the stable public URL key). Deliberately separate from
    /// the legacy website `Job` table, which is bilingual marketing content with no workflow.
    [Table("job_circulars")]
    [Index(nameof(Code), IsUnique = true)]
    [Index(nameof(Slug), IsUnique = true)]
    public class JobCircular : BaseEntity
    {
        /// Human-friendly reference, e.g. JC-2026-001. Candidates quote it when applying by email.
        [Required]
        [Column("code", TypeName = "varchar(30)")]
        [JsonPropertyName("code")]
        [MaxLength(30)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [Column("title", TypeName = "nvarchar(255)")]
        [JsonPropertyName("title")]
        [MaxLength(255)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Column("slug", TypeName = "varchar(300)")]
        [JsonPropertyName("slug")]
        [MaxLength(300)]
        public string Slug { get; set; } = string.Empty;

        [Column("department_id")]
        [JsonPropertyName("department_id")]
        public int? DepartmentId { get; set; }

        [Column("branch_id")]
        [JsonPropertyName("branch_id")]
        public int? BranchId { get; set; }

        [Column("location", TypeName = "nvarchar(255)")]
        [JsonPropertyName("location")]
        [MaxLength(255)]
        public string? Location { get; set; }

        [Column("employment_type")]
        [JsonPropertyName("employment_type")]
        public EEmploymentType EmploymentType { get; set; } = EEmploymentType.FullTime;

        [Column("vacancy")]
        [JsonPropertyName("vacancy")]
        public int Vacancy { get; set; } = 1;

        /// Years of experience.
        [Column("experience_min")]
        [JsonPropertyName("experience_min")]
        public int? ExperienceMin { get; set; }

        [Column("experience_max")]
        [JsonPropertyName("experience_max")]
        public int? ExperienceMax { get; set; }

        [Column("salary_min", TypeName = "decimal(18,2)")]
        [JsonPropertyName("salary_min")]
        public decimal? SalaryMin { get; set; }

        [Column("salary_max", TypeName = "decimal(18,2)")]
        [JsonPropertyName("salary_max")]
        public decimal? SalaryMax { get; set; }

        [Column("is_salary_negotiable")]
        [JsonPropertyName("is_salary_negotiable")]
        public bool IsSalaryNegotiable { get; set; }

        [Column("education", TypeName = "nvarchar(500)")]
        [JsonPropertyName("education")]
        [MaxLength(500)]
        public string? Education { get; set; }

        /// Comma-separated skill tags (e.g. "Excel, Sales, Negotiation").
        [Column("skills", TypeName = "nvarchar(1000)")]
        [JsonPropertyName("skills")]
        [MaxLength(1000)]
        public string? Skills { get; set; }

        [Column("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [Column("responsibilities")]
        [JsonPropertyName("responsibilities")]
        public string? Responsibilities { get; set; }

        [Column("requirements")]
        [JsonPropertyName("requirements")]
        public string? Requirements { get; set; }

        [Column("benefits")]
        [JsonPropertyName("benefits")]
        public string? Benefits { get; set; }

        /// Application deadline, Unix milliseconds. Null = open until closed manually.
        [Column("deadline")]
        [JsonPropertyName("deadline")]
        public long? Deadline { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public EJobCircularStatus Status { get; set; } = EJobCircularStatus.Draft;

        /// Set the first time the circular is published. Unix milliseconds.
        [Column("published_at")]
        [JsonPropertyName("published_at")]
        public long? PublishedAt { get; set; }

        [ForeignKey(nameof(DepartmentId))]
        [JsonIgnore]
        public virtual Department? Department { get; set; }

        [ForeignKey(nameof(BranchId))]
        [JsonIgnore]
        public virtual Branch? Branch { get; set; }

        [JsonIgnore]
        public virtual ICollection<Candidate> Candidates { get; set; } = new List<Candidate>();
    }
}
