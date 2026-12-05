using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    /// A lead from the public "services" pages: a home loan application (property -> bank -> quick apply) or an interior design request.
    /// One inbox for staff (Website management > Service requests); the fields that do not apply to a kind stay empty.
    [Table("service_requests")]
    public class ServiceRequest : BaseEntity
    {
        public const string HomeLoan = "home_loan";
        public const string Interior = "interior";
        public static readonly string[] Kinds = { HomeLoan, Interior };
        public static readonly string[] Statuses = { "New", "Contacted", "InProgress", "Done", "Closed" };

        [Required, MaxLength(20)] [Column("kind")] [JsonPropertyName("kind")] public string Kind { get; set; } = HomeLoan;
        [Required, MaxLength(120)] [Column("name")] [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [Required, MaxLength(30)] [Column("phone")] [JsonPropertyName("phone")] public string Phone { get; set; } = string.Empty;
        [MaxLength(200)] [Column("email")] [JsonPropertyName("email")] public string? Email { get; set; }
        [MaxLength(60)] [Column("preferred_time")] [JsonPropertyName("preferred_time")] public string? PreferredTime { get; set; }
        [MaxLength(1000)] [Column("message")] [JsonPropertyName("message")] public string? Message { get; set; }

        // home loan
        [MaxLength(50)] [Column("property_id")] [JsonPropertyName("property_id")] public string? PropertyId { get; set; }
        [MaxLength(300)] [Column("property_title")] [JsonPropertyName("property_title")] public string? PropertyTitle { get; set; }
        [Column("bank_id")] [JsonPropertyName("bank_id")] public int? BankId { get; set; }
        [MaxLength(200)] [Column("bank_name")] [JsonPropertyName("bank_name")] public string? BankName { get; set; }
        [Column("loan_amount", TypeName = "decimal(18,2)")] [JsonPropertyName("loan_amount")] public decimal? LoanAmount { get; set; }
        [Column("monthly_income", TypeName = "decimal(18,2)")] [JsonPropertyName("monthly_income")] public decimal? MonthlyIncome { get; set; }
        [MaxLength(100)] [Column("profession")] [JsonPropertyName("profession")] public string? Profession { get; set; }

        // interior
        [MaxLength(255)] [Column("interior_slug")] [JsonPropertyName("interior_slug")] public string? InteriorSlug { get; set; }
        [MaxLength(500)] [Column("interior_title")] [JsonPropertyName("interior_title")] public string? InteriorTitle { get; set; }
        [MaxLength(60)] [Column("space_type")] [JsonPropertyName("space_type")] public string? SpaceType { get; set; }
        [MaxLength(200)] [Column("location")] [JsonPropertyName("location")] public string? Location { get; set; }
        [Column("size_sqft", TypeName = "decimal(18,2)")] [JsonPropertyName("size_sqft")] public decimal? SizeSqft { get; set; }
        [MaxLength(100)] [Column("budget")] [JsonPropertyName("budget")] public string? Budget { get; set; }

        // staff
        [Required, MaxLength(20)] [Column("lead_status")] [JsonPropertyName("lead_status")] public string LeadStatus { get; set; } = "New";
        [MaxLength(1000)] [Column("note")] [JsonPropertyName("note")] public string? Note { get; set; }
        [MaxLength(40)] [Column("source")] [JsonPropertyName("source")] public string? Source { get; set; }
    }
}
