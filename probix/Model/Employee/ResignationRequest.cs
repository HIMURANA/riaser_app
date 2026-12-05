using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Employee
{
    public class ResignationApplyRequest
    {
        [Required]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Required]
        [JsonPropertyName("last_working_date")]
        public long LastWorkingDate { get; set; }

        [Required(ErrorMessage = "Please explain your reason for resigning.")]
        [MinLength(10, ErrorMessage = "Please provide a bit more detail (at least 10 characters).")]
        [JsonPropertyName("reason")]
        public string Reason { get; set; } = string.Empty;
    }

    public class ResignationActionRequest
    {
        [JsonPropertyName("note")]
        public string? Note { get; set; }
    }
}
