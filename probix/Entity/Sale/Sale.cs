using ProBix.Entity.Auth;
using ProBix.Entity.Master;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Sale
{
    [Table("sale")]
    public class Sale : BaseEntity
    {
        [Required]
        [Column("product_id")]
        [JsonPropertyName("product_id")]
        public int ProductId { get; set; }

        [Column("month")]
        [JsonPropertyName("month")]
        public int Month { get; set; }

        [Column("year")]
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [Column("sale_date")]
        [JsonPropertyName("sale_date")]
        public long SaleDate { get; set; }

        /// The commission the company receives from this sale (not sale price minus purchase cost).
        [Column("total_commission")]
        [JsonPropertyName("total_commission")]
        public decimal TotalCommission { get; set; }

        /// Stored snapshot = TotalCommission - Sum(SaleExpense.Amount), recomputed on Confirm.
        [Column("net_commission")]
        [JsonPropertyName("net_commission")]
        public decimal NetCommission { get; set; }

        /// Which office (e.g. Uttara, Bashundhara) this deal belongs to.
        [Required]
        [Column("branch_id")]
        [JsonPropertyName("branch_id")]
        public int BranchId { get; set; }

        [Required]
        [Column("sale_person_id")]
        [JsonPropertyName("sale_person_id")]
        public int SalePersonId { get; set; }

        [Column("product_person_id")]
        [JsonPropertyName("product_person_id")]
        public int? ProductPersonId { get; set; }

        [Column("data_collector_id")]
        [JsonPropertyName("data_collector_id")]
        public int? DataCollectorId { get; set; }

        [Column("lead_source_person_id")]
        [JsonPropertyName("lead_source_person_id")]
        public int? LeadSourcePersonId { get; set; }

        /// Sales/Product Manager override-commission slot (2% Manager rate in the current policy).
        [Column("manager_id")]
        [JsonPropertyName("manager_id")]
        public int? ManagerId { get; set; }

        /// The six flat per-sale stipend participant slots below are Purpose-agnostic support-function
        /// payouts (Call Center/Marketing/Accounts/HR/Legal/Support), independent of the profit-based
        /// commission participants above.
        [Column("call_center_person_id")]
        [JsonPropertyName("call_center_person_id")]
        public int? CallCenterPersonId { get; set; }

        [Column("accounts_person_id")]
        [JsonPropertyName("accounts_person_id")]
        public int? AccountsPersonId { get; set; }

        [Column("hr_person_id")]
        [JsonPropertyName("hr_person_id")]
        public int? HrPersonId { get; set; }

        /// Only populated when Legal actually got involved on this particular deed.
        [Column("legal_person_id")]
        [JsonPropertyName("legal_person_id")]
        public int? LegalPersonId { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public ESaleStatus Status { get; set; } = ESaleStatus.Draft;

        [Column("confirmed_at")]
        [JsonPropertyName("confirmed_at")]
        public long? ConfirmedAt { get; set; }

        [Column("confirmed_by")]
        [JsonPropertyName("confirmed_by")]
        public int? ConfirmedBy { get; set; }

        [Column("note")]
        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [ForeignKey(nameof(ProductId))]
        public virtual ProductBasicInfo? Product { get; set; }

        [ForeignKey(nameof(BranchId))]
        public virtual Branch? Branch { get; set; }

        [ForeignKey(nameof(SalePersonId))]
        public virtual User? SalePerson { get; set; }

        [ForeignKey(nameof(ProductPersonId))]
        public virtual User? ProductPerson { get; set; }

        [ForeignKey(nameof(DataCollectorId))]
        public virtual User? DataCollector { get; set; }

        [ForeignKey(nameof(LeadSourcePersonId))]
        public virtual User? LeadSourcePerson { get; set; }

        [ForeignKey(nameof(ManagerId))]
        public virtual User? Manager { get; set; }

        [ForeignKey(nameof(CallCenterPersonId))]
        public virtual User? CallCenterPerson { get; set; }

        [ForeignKey(nameof(AccountsPersonId))]
        public virtual User? AccountsPerson { get; set; }

        [ForeignKey(nameof(HrPersonId))]
        public virtual User? HrPerson { get; set; }

        [ForeignKey(nameof(LegalPersonId))]
        public virtual User? LegalPerson { get; set; }

        [JsonPropertyName("expenses")]
        public virtual ICollection<SaleExpense>? Expenses { get; set; }

        [JsonPropertyName("individual_commissions")]
        public virtual ICollection<SaleIndividualCommission>? IndividualCommissions { get; set; }

        /// Marketing and Support Staff stipend slots allow multiple participants per sale (unlike the
        /// other single-user stipend slots above), so they're modeled as child rows rather than a scalar FK.
        [JsonPropertyName("marketing_persons")]
        public virtual ICollection<SaleMarketingPerson>? MarketingPersons { get; set; }

        [JsonPropertyName("support_staff_persons")]
        public virtual ICollection<SaleSupportStaffPerson>? SupportStaffPersons { get; set; }
    }

    [Table("sale_expense")]
    public class SaleExpense : BaseEntity
    {
        [Column("sale_id")]
        [JsonPropertyName("sale_id")]
        public int SaleId { get; set; }

        [Required]
        [Column("label")]
        [MaxLength(255)]
        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [Column("amount")]
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [ForeignKey(nameof(SaleId))]
        [JsonIgnore]
        public virtual Sale? Sale { get; set; }
    }

    [Table("sale_individual_commission")]
    public class SaleIndividualCommission : BaseEntity
    {
        [Column("sale_id")]
        [JsonPropertyName("sale_id")]
        public int SaleId { get; set; }

        [Required]
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("amount")]
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [Column("note")]
        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [ForeignKey(nameof(SaleId))]
        [JsonIgnore]
        public virtual Sale? Sale { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }
    }

    [Table("sale_marketing_person")]
    public class SaleMarketingPerson : BaseEntity
    {
        [Column("sale_id")]
        [JsonPropertyName("sale_id")]
        public int SaleId { get; set; }

        [Required]
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [ForeignKey(nameof(SaleId))]
        [JsonIgnore]
        public virtual Sale? Sale { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }
    }

    [Table("sale_support_staff_person")]
    public class SaleSupportStaffPerson : BaseEntity
    {
        [Column("sale_id")]
        [JsonPropertyName("sale_id")]
        public int SaleId { get; set; }

        [Required]
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [ForeignKey(nameof(SaleId))]
        [JsonIgnore]
        public virtual Sale? Sale { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ESaleStatus
    {
        Draft,
        Confirmed
    }
}
