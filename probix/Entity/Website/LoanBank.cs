using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("loan_banks")]
    public class LoanBank : BaseEntity
    {
        [Required]
        [Column("bank_name")]
        [JsonPropertyName("bank_name")]
        [MaxLength(255)]
        public string BankName { get; set; } = string.Empty;

        [Column("logo")]
        [JsonPropertyName("logo")]
        [MaxLength(500)]
        public string? Logo { get; set; }

        [Column("interest_rate")]
        [JsonPropertyName("interest_rate")]
        [MaxLength(100)]
        public string? InterestRate { get; set; }

        [Column("max_loan_amount")]
        [JsonPropertyName("max_loan_amount")]
        [MaxLength(100)]
        public string? MaxLoanAmount { get; set; }

        [Column("max_tenure")]
        [JsonPropertyName("max_tenure")]
        [MaxLength(100)]
        public string? MaxTenure { get; set; }

        [Column("processing_fee")]
        [JsonPropertyName("processing_fee")]
        [MaxLength(100)]
        public string? ProcessingFee { get; set; }


        [Column("rate_min", TypeName = "decimal(6,2)")]
        [JsonPropertyName("rate_min")]
        public decimal? RateMin { get; set; }

        [Column("rate_max", TypeName = "decimal(6,2)")]
        [JsonPropertyName("rate_max")]
        public decimal? RateMax { get; set; }

        [Column("max_ltv_percent", TypeName = "decimal(5,2)")]
        [JsonPropertyName("max_ltv_percent")]
        public decimal? MaxLtvPercent { get; set; }

        [Column("tenure_years")]
        [JsonPropertyName("tenure_years")]
        public int? TenureYears { get; set; }

        [Column("rates_updated_at")]
        [JsonPropertyName("rates_updated_at")]
        public long? RatesUpdatedAt { get; set; }

        [Column("source")]
        [JsonPropertyName("source")]
        [MaxLength(100)]
        public string? Source { get; set; }

        [Column("website_url")]
        [JsonPropertyName("website_url")]
        [MaxLength(500)]
        public string? WebsiteUrl { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
