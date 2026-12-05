using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class RecipientGroupClientRequest
    {
        [Required]
        [JsonPropertyName("group_id")]
        public int GroupId { get; set; }

        [JsonPropertyName("client_name")]
        [MaxLength(255)]
        public string? ClientName { get; set; }

        [Required]
        [JsonPropertyName("phone_no")]
        [MaxLength(50)]
        public string PhoneNo { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class RecipientGroupClientUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("group_id")]
        public int? GroupId { get; set; }

        [JsonPropertyName("client_name")]
        [MaxLength(255)]
        public string? ClientName { get; set; }

        [JsonPropertyName("phone_no")]
        [MaxLength(50)]
        public string? PhoneNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
