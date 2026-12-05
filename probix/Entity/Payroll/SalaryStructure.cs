using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Payroll
{
    [Table("salary_structure")]
    public class SalaryStructure : BaseEntity
    {
        [Required]
        [Column("name")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        /// Null = the company-wide default template. Set = one employee's override structure.
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int? UserId { get; set; }

        [Column("is_default")]
        [JsonPropertyName("isDefault")]
        public bool IsDefault { get; set; } = false;

        [Column("is_active")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(UserId))]
        [JsonIgnore]
        public virtual User? User { get; set; }

        [JsonPropertyName("items")]
        public virtual ICollection<SalaryStructureItem>? Items { get; set; }
    }

    [Table("salary_structure_item")]
    public class SalaryStructureItem : BaseEntity
    {
        [Column("salary_structure_id")]
        [JsonPropertyName("salary_structure_id")]
        public int SalaryStructureId { get; set; }

        [Column("pay_head_type_id")]
        [JsonPropertyName("pay_head_type_id")]
        public int PayHeadTypeId { get; set; }

        [Column("percentage")]
        [JsonPropertyName("percentage")]
        public decimal? Percentage { get; set; }

        [Column("fixed_amount")]
        [JsonPropertyName("fixed_amount")]
        public decimal? FixedAmount { get; set; }

        [Column("sort_order")]
        [JsonPropertyName("sort_order")]
        public int SortOrder { get; set; } = 0;

        [ForeignKey(nameof(SalaryStructureId))]
        [JsonIgnore]
        public virtual SalaryStructure? SalaryStructure { get; set; }

        [ForeignKey(nameof(PayHeadTypeId))]
        public virtual PayHeadType? PayHeadType { get; set; }
    }
}
