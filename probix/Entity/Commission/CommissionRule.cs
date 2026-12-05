using ProBix.Entity.Auth;
using ProBix.Entity.Master;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Commission
{
    [Table("commission_rule")]
    public class CommissionRule : BaseEntity
    {
        [Required]
        [Column("participant_type")]
        [JsonPropertyName("participant_type")]
        public ECommissionParticipantType ParticipantType { get; set; }

        /// Null = applies to all purposes (wildcard). A purpose-specific row takes priority over a
        /// wildcard row within the same scope tier — see CommissionRuleResolver.
        [Column("purpose")]
        [JsonPropertyName("purpose")]
        public PurposeType? Purpose { get; set; }

        /// Exactly one scope applies per row: UserId set (individual override), or RoleId+DepartmentId set,
        /// or RoleId set alone, or DepartmentId set alone. Enforced in the controller, not the DB.
        [Column("role_id")]
        [JsonPropertyName("role_id")]
        public int? RoleId { get; set; }

        [Column("department_id")]
        [JsonPropertyName("department_id")]
        public int? DepartmentId { get; set; }

        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int? UserId { get; set; }

        [Column("mode")]
        [JsonPropertyName("mode")]
        public ECommissionRuleMode Mode { get; set; } = ECommissionRuleMode.Percentage;

        /// Required when Mode == Percentage; null when Mode == FixedAmount.
        [Column("percentage")]
        [JsonPropertyName("percentage")]
        public decimal? Percentage { get; set; }

        /// Required when Mode == FixedAmount (the flat per-sale stipends); null when Mode == Percentage.
        [Column("fixed_amount")]
        [JsonPropertyName("fixed_amount")]
        public decimal? FixedAmount { get; set; }

        /// Extra percentage points added on top of Percentage when the participant sold the deal from
        /// their own generated lead (Sale.LeadSourcePersonId == the participant's own id). Only meaningful
        /// when Mode == Percentage.
        [Column("self_generated_bonus_percentage")]
        [JsonPropertyName("self_generated_bonus_percentage")]
        public decimal? SelfGeneratedBonusPercentage { get; set; }

        [Column("is_active")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [Column("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [ForeignKey(nameof(RoleId))]
        public virtual Role? Role { get; set; }

        [ForeignKey(nameof(DepartmentId))]
        public virtual Department? Department { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ECommissionRuleMode
    {
        Percentage = 0,
        FixedAmount = 1
    }

    /// Shared between CommissionRule.ParticipantType and SaleCommissionEntry.ParticipantType.
    /// The first five values (0-4) are already stored in production data for both tables — never
    /// reorder or insert before them; only append new members after Individual=4.
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ECommissionParticipantType
    {
        SalePerson = 0,
        ProductPerson = 1,
        DataCollector = 2,
        LeadSourcePerson = 3,
        /// Manual ad-hoc bonus row (SaleIndividualCommission) — never used as a CommissionRule.ParticipantType.
        Individual = 4,
        Marketing = 5,
        Accounts = 6,
        HR = 7,
        Legal = 8,
        SupportStaff = 9,
        Manager = 10,
        CallCenter = 11
    }
}
