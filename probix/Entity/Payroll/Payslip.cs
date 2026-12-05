using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Payroll
{
    [Table("payslip")]
    public class Payslip : BaseEntity
    {
        [Column("payroll_run_id")]
        [JsonPropertyName("payroll_run_id")]
        public int PayrollRunId { get; set; }

        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("month")]
        [JsonPropertyName("month")]
        public int Month { get; set; }

        [Column("year")]
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [Column("gross_salary")]
        [JsonPropertyName("gross_salary")]
        public decimal GrossSalary { get; set; }

        [Column("calendar_days")]
        [JsonPropertyName("calendar_days")]
        public int CalendarDays { get; set; }

        [Column("working_days")]
        [JsonPropertyName("working_days")]
        public int WorkingDays { get; set; }

        [Column("present_days")]
        [JsonPropertyName("present_days")]
        public decimal PresentDays { get; set; }

        [Column("paid_leave_days")]
        [JsonPropertyName("paid_leave_days")]
        public decimal PaidLeaveDays { get; set; }

        [Column("absent_days")]
        [JsonPropertyName("absent_days")]
        public decimal AbsentDays { get; set; }

        [Column("late_count")]
        [JsonPropertyName("late_count")]
        public int LateCount { get; set; }

        [Column("late_deduction_days")]
        [JsonPropertyName("late_deduction_days")]
        public decimal LateDeductionDays { get; set; }

        [Column("per_day_rate")]
        [JsonPropertyName("per_day_rate")]
        public decimal PerDayRate { get; set; }

        [Column("total_earnings")]
        [JsonPropertyName("total_earnings")]
        public decimal TotalEarnings { get; set; }

        [Column("total_deductions")]
        [JsonPropertyName("total_deductions")]
        public decimal TotalDeductions { get; set; }

        [Column("net_pay")]
        [JsonPropertyName("net_pay")]
        public decimal NetPay { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public EPayrollRunStatus Status { get; set; } = EPayrollRunStatus.Draft;

        [ForeignKey(nameof(PayrollRunId))]
        [JsonIgnore]
        public virtual PayrollRun? PayrollRun { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }

        [JsonPropertyName("lines")]
        public virtual ICollection<PayslipLine>? Lines { get; set; }
    }

    [Table("payslip_line")]
    public class PayslipLine : BaseEntity
    {
        [Column("payslip_id")]
        [JsonPropertyName("payslip_id")]
        public int PayslipId { get; set; }

        [Column("pay_head_type_id")]
        [JsonPropertyName("pay_head_type_id")]
        public int PayHeadTypeId { get; set; }

        [Column("line_type")]
        [JsonPropertyName("line_type")]
        public EPayHeadCategory LineType { get; set; }

        [Column("label")]
        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [Column("amount")]
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        /// Set only for Penalty/Advance Adjustment/Others lines sourced from a PayrollAdjustment.
        [Column("source_adjustment_id")]
        [JsonPropertyName("source_adjustment_id")]
        public int? SourceAdjustmentId { get; set; }

        /// Set only for commission lines sourced from a SaleCommissionEntry.
        [Column("source_sale_commission_id")]
        [JsonPropertyName("source_sale_commission_id")]
        public int? SourceSaleCommissionId { get; set; }

        [Column("note")]
        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [ForeignKey(nameof(PayslipId))]
        [JsonIgnore]
        public virtual Payslip? Payslip { get; set; }

        [ForeignKey(nameof(PayHeadTypeId))]
        public virtual PayHeadType? PayHeadType { get; set; }
    }
}
