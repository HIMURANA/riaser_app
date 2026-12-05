using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Employee
{
    [Table("job_experience")]
    public class JobExperience : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("company_name")]
        [JsonPropertyName("company_name")]
        public string? CompanyName { get; set; }

        [Column("company_address")]
        [JsonPropertyName("company_address")]
        public string? CompanyAddress { get; set; }

        [Column("company_phone")]
        [JsonPropertyName("company_phone")]
        public string? CompanyPhone { get; set; }

        [Column("designation")]
        [JsonPropertyName("designation")]
        public string? Designation { get; set; }

        [Column("joining_date")]
        [JsonPropertyName("joining_date")]
        public long? JoiningDate { get; set; }

        [Column("retirement_date")]
        [JsonPropertyName("retirement_date")]
        public long? RetirementDate { get; set; }

        [Column("is_verified")]
        [JsonPropertyName("is_verified")]
        public bool IsVerified { get; set; } = false;

        [Column("verified_by")]
        [JsonPropertyName("verified_by")]
        public int? VerifiedBy { get; set; }

        [Column("verified_at")]
        [JsonPropertyName("verified_at")]
        public long? VerifiedAt { get; set; }

        [ForeignKey(nameof(UserId))]
        [JsonIgnore]
        public virtual User? User { get; set; }
    }
}
