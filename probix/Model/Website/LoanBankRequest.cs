using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class LoanBankRequest
    {
        [Required]
        [JsonPropertyName("bank_name")]
        [MaxLength(255)]
        public string BankName { get; set; } = string.Empty;

        [JsonPropertyName("logo")]
        [MaxLength(500)]
        public string? Logo { get; set; }

        [JsonPropertyName("interest_rate")]
        [MaxLength(100)]
        public string? InterestRate { get; set; }

        [JsonPropertyName("max_loan_amount")]
        [MaxLength(100)]
        public string? MaxLoanAmount { get; set; }

        [JsonPropertyName("max_tenure")]
        [MaxLength(100)]
        public string? MaxTenure { get; set; }

        [JsonPropertyName("processing_fee")]
        [MaxLength(100)]
        public string? ProcessingFee { get; set; }

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
        [JsonPropertyName("rate_min")]
        public decimal? RateMin { get; set; }

        [JsonPropertyName("rate_max")]
        public decimal? RateMax { get; set; }

        [JsonPropertyName("max_ltv_percent")]
        public decimal? MaxLtvPercent { get; set; }

        [JsonPropertyName("tenure_years")]
        public int? TenureYears { get; set; }

        [JsonPropertyName("rates_updated_at")]
        public long? RatesUpdatedAt { get; set; }

        [JsonPropertyName("source")]
        [MaxLength(100)]
        public string? Source { get; set; }

        [JsonPropertyName("website_url")]
        [MaxLength(500)]
        public string? WebsiteUrl { get; set; }

    }

    public class LoanBankUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("bank_name")]
        [MaxLength(255)]
        public string? BankName { get; set; }

        [JsonPropertyName("logo")]
        [MaxLength(500)]
        public string? Logo { get; set; }

        [JsonPropertyName("interest_rate")]
        [MaxLength(100)]
        public string? InterestRate { get; set; }

        [JsonPropertyName("max_loan_amount")]
        [MaxLength(100)]
        public string? MaxLoanAmount { get; set; }

        [JsonPropertyName("max_tenure")]
        [MaxLength(100)]
        public string? MaxTenure { get; set; }

        [JsonPropertyName("processing_fee")]
        [MaxLength(100)]
        public string? ProcessingFee { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
        [JsonPropertyName("rate_min")]
        public decimal? RateMin { get; set; }

        [JsonPropertyName("rate_max")]
        public decimal? RateMax { get; set; }

        [JsonPropertyName("max_ltv_percent")]
        public decimal? MaxLtvPercent { get; set; }

        [JsonPropertyName("tenure_years")]
        public int? TenureYears { get; set; }

        [JsonPropertyName("rates_updated_at")]
        public long? RatesUpdatedAt { get; set; }

        [JsonPropertyName("source")]
        [MaxLength(100)]
        public string? Source { get; set; }

        [JsonPropertyName("website_url")]
        [MaxLength(500)]
        public string? WebsiteUrl { get; set; }

    }
}
