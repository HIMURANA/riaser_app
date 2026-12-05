using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Sale
{
    public class SaleExpenseRequest
    {
        [Required]
        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }
    }

    public class SaleIndividualCommissionRequest
    {
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("note")]
        public string? Note { get; set; }
    }

    public class SaleRequest
    {
        public int? Id { get; set; }

        [JsonPropertyName("product_id")]
        public int ProductId { get; set; }

        [JsonPropertyName("month")]
        public int Month { get; set; }

        [JsonPropertyName("year")]
        public int Year { get; set; }

        [JsonPropertyName("sale_date")]
        public long SaleDate { get; set; }

        [JsonPropertyName("total_commission")]
        public decimal TotalCommission { get; set; }

        [JsonPropertyName("branch_id")]
        public int BranchId { get; set; }

        [JsonPropertyName("sale_person_id")]
        public int SalePersonId { get; set; }

        [JsonPropertyName("product_person_id")]
        public int? ProductPersonId { get; set; }

        [JsonPropertyName("data_collector_id")]
        public int? DataCollectorId { get; set; }

        [JsonPropertyName("lead_source_person_id")]
        public int? LeadSourcePersonId { get; set; }

        [JsonPropertyName("manager_id")]
        public int? ManagerId { get; set; }

        [JsonPropertyName("call_center_person_id")]
        public int? CallCenterPersonId { get; set; }

        [JsonPropertyName("marketing_person_ids")]
        public List<int> MarketingPersonIds { get; set; } = new();

        [JsonPropertyName("accounts_person_id")]
        public int? AccountsPersonId { get; set; }

        [JsonPropertyName("hr_person_id")]
        public int? HrPersonId { get; set; }

        [JsonPropertyName("legal_person_id")]
        public int? LegalPersonId { get; set; }

        [JsonPropertyName("support_staff_person_ids")]
        public List<int> SupportStaffPersonIds { get; set; } = new();

        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [JsonPropertyName("expenses")]
        public List<SaleExpenseRequest> Expenses { get; set; } = new();

        [JsonPropertyName("individual_commissions")]
        public List<SaleIndividualCommissionRequest> IndividualCommissions { get; set; } = new();
    }
}
