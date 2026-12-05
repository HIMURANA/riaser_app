using System.Text.Json.Serialization;

namespace ProBix.Model.Payroll
{
    public class PayrollGenerateRequest
    {
        [JsonPropertyName("month")]
        public int Month { get; set; }

        [JsonPropertyName("year")]
        public int Year { get; set; }

        [JsonPropertyName("branch_id")]
        public int? BranchId { get; set; }

        [JsonPropertyName("department_id")]
        public int? DepartmentId { get; set; }
    }
}
