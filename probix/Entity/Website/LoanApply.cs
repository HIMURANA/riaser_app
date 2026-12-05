using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("loan_applies")]
    public class LoanApply : BaseEntity
    {
        [Required]
        [Column("name")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("email")]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [Column("phone")]
        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [Column("bank_id")]
        [JsonPropertyName("bank_id")]
        public int BankId { get; set; }

        [Column("loan_amount")]
        [JsonPropertyName("loan_amount")]
        [MaxLength(100)]
        public string? LoanAmount { get; set; }

        [Column("monthly_income")]
        [JsonPropertyName("monthly_income")]
        [MaxLength(100)]
        public string? MonthlyIncome { get; set; }

        [Column("profession")]
        [JsonPropertyName("profession")]
        [MaxLength(255)]
        public string? Profession { get; set; }

        [Column("city")]
        [JsonPropertyName("city")]
        [MaxLength(100)]
        public string? City { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
