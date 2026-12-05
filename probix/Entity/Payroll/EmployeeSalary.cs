using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Payroll
{
    [Table("employee_salary")]
    public class EmployeeSalary : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("gross_salary")]
        [JsonPropertyName("gross_salary")]
        public decimal GrossSalary { get; set; }

        /// Null = use the company default structure at generation time. Set = this employee's custom override.
        [Column("salary_structure_id")]
        [JsonPropertyName("salary_structure_id")]
        public int? SalaryStructureId { get; set; }

        [Column("effective_from")]
        [JsonPropertyName("effective_from")]
        public long EffectiveFrom { get; set; }

        [Column("is_active")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [Column("note")]
        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [ForeignKey(nameof(UserId))]
        [JsonIgnore]
        public virtual User? User { get; set; }

        [ForeignKey(nameof(SalaryStructureId))]
        public virtual SalaryStructure? SalaryStructure { get; set; }
    }
}
