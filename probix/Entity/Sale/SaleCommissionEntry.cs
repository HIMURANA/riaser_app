using ProBix.Entity.Auth;
using ProBix.Entity.Commission;
using ProBix.Entity.Payroll;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Sale
{
    /// One row per payout generated when a Sale is confirmed — either resolved from a CommissionRule
    /// (rule-based participants) or copied straight from a SaleIndividualCommission (manual bonus rows).
    [Table("sale_commission_entry")]
    public class SaleCommissionEntry : BaseEntity
    {
        [Column("sale_id")]
        [JsonPropertyName("sale_id")]
        public int SaleId { get; set; }

        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("participant_type")]
        [JsonPropertyName("participant_type")]
        public ECommissionParticipantType ParticipantType { get; set; }

        /// Null for Individual (manual bonus) rows — those aren't resolved from a rule.
        [Column("commission_rule_id")]
        [JsonPropertyName("commission_rule_id")]
        public int? CommissionRuleId { get; set; }

        /// Snapshot of the rate applied; null for Individual rows.
        [Column("percentage")]
        [JsonPropertyName("percentage")]
        public decimal? Percentage { get; set; }

        /// Snapshot of the Sale's NetCommission used as the % base; null for Individual rows.
        [Column("net_commission_base")]
        [JsonPropertyName("net_commission_base")]
        public decimal? NetCommissionBase { get; set; }

        [Column("amount")]
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [Column("month")]
        [JsonPropertyName("month")]
        public int Month { get; set; }

        [Column("year")]
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public EAdjustmentStatus Status { get; set; } = EAdjustmentStatus.Pending;

        [Column("applied_payslip_id")]
        [JsonPropertyName("applied_payslip_id")]
        public int? AppliedPayslipId { get; set; }

        /// Free-text note distinguishing special entries (e.g. the self-generated-lead 40% split) from a
        /// participant's normal commission entry when both exist for the same user/sale.
        [Column("note")]
        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [ForeignKey(nameof(SaleId))]
        public virtual Sale? Sale { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }

        [ForeignKey(nameof(CommissionRuleId))]
        public virtual CommissionRule? CommissionRule { get; set; }
    }
}
