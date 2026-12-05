using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Employee
{
    public class EmployeeRoleInput
    {
        [JsonPropertyName("role_id")] public int RoleId { get; set; }
        [JsonPropertyName("branch_id")] public int BranchId { get; set; }
    }

    /// HR creates a Probix account for a new employee: the same fields as sign-up, plus joining date, roles and
    /// (optionally) the starting salary and the candidate this person was hired from.
    public class EmployeeCreateRequest
    {
        [Required, MaxLength(500)]
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        [JsonPropertyName("phone")] public string Phone { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        [JsonPropertyName("email")] public string Email { get; set; } = string.Empty;

        /// Leave empty to have a temporary password generated.
        [JsonPropertyName("password")] public string? Password { get; set; }

        [MaxLength(100)] [JsonPropertyName("employee_id")] public string? EmployeeId { get; set; }

        /// Date-only, Unix ms at UTC midnight.
        [JsonPropertyName("joining_date")] public long? JoiningDate { get; set; }
        [JsonPropertyName("dob")] public long? Dob { get; set; }
        [MaxLength(100)] [JsonPropertyName("alternative_phone")] public string? AlternativePhone { get; set; }
        [JsonPropertyName("address")] public string? Address { get; set; }

        [JsonPropertyName("roles")] public List<EmployeeRoleInput> Roles { get; set; } = new();

        /// Creates the employee's starting salary record for payroll (effective from the joining date).
        [Range(0, 1_000_000_000)] [JsonPropertyName("gross_salary")] public decimal? GrossSalary { get; set; }

        /// Set when converting a hired candidate: links the new account to them and marks them as joined.
        [JsonPropertyName("candidate_id")] public int? CandidateId { get; set; }

        [JsonPropertyName("send_welcome_email")] public bool SendWelcomeEmail { get; set; }
    }
}
