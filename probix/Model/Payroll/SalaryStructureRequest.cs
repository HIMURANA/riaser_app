using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Payroll
{
    public class SalaryStructureItemRequest
    {
        [JsonPropertyName("pay_head_type_id")]
        public int PayHeadTypeId { get; set; }

        [JsonPropertyName("percentage")]
        public decimal? Percentage { get; set; }

        [JsonPropertyName("fixed_amount")]
        public decimal? FixedAmount { get; set; }

        [JsonPropertyName("sort_order")]
        public int SortOrder { get; set; }
    }

    public class SalaryStructureRequest
    {
        public int? Id { get; set; }

        [Required]
        [StringLength(255)]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// Null = company default template. Set = this employee's override structure.
        [JsonPropertyName("user_id")]
        public int? UserId { get; set; }

        [JsonPropertyName("items")]
        public List<SalaryStructureItemRequest> Items { get; set; } = new();
    }
}
