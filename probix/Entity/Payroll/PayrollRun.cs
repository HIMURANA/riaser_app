using ProBix.Entity.Master;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Payroll
{
    [Table("payroll_run")]
    public class PayrollRun : BaseEntity
    {
        [Column("month")]
        [JsonPropertyName("month")]
        public int Month { get; set; }

        [Column("year")]
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [Column("branch_id")]
        [JsonPropertyName("branch_id")]
        public int? BranchId { get; set; }

        [Column("department_id")]
        [JsonPropertyName("department_id")]
        public int? DepartmentId { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public EPayrollRunStatus Status { get; set; } = EPayrollRunStatus.Draft;

        [Column("generated_at")]
        [JsonPropertyName("generated_at")]
        public long GeneratedAt { get; set; }

        [Column("finalized_at")]
        [JsonPropertyName("finalized_at")]
        public long? FinalizedAt { get; set; }

        [Column("finalized_by")]
        [JsonPropertyName("finalized_by")]
        public int? FinalizedBy { get; set; }

        [ForeignKey(nameof(BranchId))]
        public virtual Branch? Branch { get; set; }

        [ForeignKey(nameof(DepartmentId))]
        public virtual Department? Department { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EPayrollRunStatus
    {
        Draft,
        Finalized
    }
}
