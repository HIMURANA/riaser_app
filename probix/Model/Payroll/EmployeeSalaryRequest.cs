using System.Text.Json.Serialization;

namespace ProBix.Model.Payroll
{
    public class EmployeeSalaryRequest
    {
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [JsonPropertyName("gross_salary")]
        public decimal GrossSalary { get; set; }

        [JsonPropertyName("salary_structure_id")]
        public int? SalaryStructureId { get; set; }

        [JsonPropertyName("effective_from")]
        public long? EffectiveFrom { get; set; }

        [JsonPropertyName("note")]
        public string? Note { get; set; }
    }
}
