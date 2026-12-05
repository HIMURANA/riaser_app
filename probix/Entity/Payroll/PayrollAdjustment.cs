using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Payroll
{
    [Table("payroll_adjustment")]
    public class PayrollAdjustment : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("pay_head_type_id")]
        [JsonPropertyName("pay_head_type_id")]
        public int PayHeadTypeId { get; set; }

        [Column("month")]
        [JsonPropertyName("month")]
        public int Month { get; set; }

        [Column("year")]
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [Column("amount")]
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [Required]
        [Column("reason")]
        [JsonPropertyName("reason")]
        public string Reason { get; set; } = string.Empty;

        [Column("status")]
        [JsonPropertyName("status")]
        public EAdjustmentStatus Status { get; set; } = EAdjustmentStatus.Pending;

        [Column("applied_payslip_id")]
        [JsonPropertyName("applied_payslip_id")]
        public int? AppliedPayslipId { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }

        [ForeignKey(nameof(PayHeadTypeId))]
        public virtual PayHeadType? PayHeadType { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EAdjustmentStatus
    {
        Pending,
        Applied
    }
}
