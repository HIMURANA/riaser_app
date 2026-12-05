using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Payroll
{
    [Table("pay_head_type")]
    public class PayHeadType : BaseEntity
    {
        [Required]
        [Column("name")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("category")]
        [JsonPropertyName("category")]
        public EPayHeadCategory Category { get; set; }

        [Column("calculation_type")]
        [JsonPropertyName("calculation_type")]
        public EPayHeadCalculationType CalculationType { get; set; }

        [Column("default_percentage")]
        [JsonPropertyName("default_percentage")]
        public decimal? DefaultPercentage { get; set; }

        [Column("is_system_reserved")]
        [JsonPropertyName("isSystemReserved")]
        public bool IsSystemReserved { get; set; } = false;

        [Column("is_active")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [Column("sort_order")]
        [JsonPropertyName("sort_order")]
        public int SortOrder { get; set; } = 0;

        [Column("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EPayHeadCategory
    {
        Allowance,
        Deduction
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EPayHeadCalculationType
    {
        Percentage,
        Fixed,
        SystemComputed,
        Manual
    }
}
