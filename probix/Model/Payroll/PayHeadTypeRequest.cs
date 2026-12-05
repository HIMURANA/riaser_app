using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ProBix.Entity.Payroll;

namespace ProBix.Model.Payroll
{
    public class PayHeadTypeRequest
    {
        public int? Id { get; set; }

        [Required]
        [StringLength(255)]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("category")]
        public EPayHeadCategory Category { get; set; }

        [JsonPropertyName("calculation_type")]
        public EPayHeadCalculationType CalculationType { get; set; }

        [JsonPropertyName("default_percentage")]
        public decimal? DefaultPercentage { get; set; }

        [JsonPropertyName("isActive")]
        public bool? IsActive { get; set; }

        [JsonPropertyName("sort_order")]
        public int? SortOrder { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
