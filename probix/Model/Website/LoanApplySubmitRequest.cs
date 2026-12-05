using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Public (anonymous) loan application submission.
    public class LoanApplySubmitRequest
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

        [Required]
        [JsonPropertyName("bank_id")]
        public int BankId { get; set; }

        [JsonPropertyName("loan_amount")]
        [MaxLength(100)]
        public string? LoanAmount { get; set; }

        [JsonPropertyName("monthly_income")]
        [MaxLength(100)]
        public string? MonthlyIncome { get; set; }

        [JsonPropertyName("profession")]
        [MaxLength(255)]
        public string? Profession { get; set; }

        [JsonPropertyName("city")]
        [MaxLength(100)]
        public string? City { get; set; }
    }
}
