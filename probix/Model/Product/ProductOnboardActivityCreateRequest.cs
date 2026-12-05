using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Product
{
    public class ProductOnboardActivityCreateRequest
    {
        [JsonPropertyName("productIds")]
        public int[] ProductIds { get; set; } = [];

        [JsonPropertyName("status")]
        public ProductOnboardStatus Status { get; set; }

        [JsonPropertyName("visitedAt")]
        public long? VisitedAt { get; set; }

        [JsonPropertyName("isPublished")]
        public bool? IsPublished { get; set; }

        [JsonPropertyName("remarks")]
        public string? Remarks { get; set; }
    }

    public class OnboardApprovalRequest
    {
        [Required]
        [JsonPropertyName("productId")]
        public int ProductId { get; set; }

        [Required]
        [JsonPropertyName("propertyId")]
        public string? PropertyId { get; set; }

        [JsonPropertyName("isPublished")]
        public bool? IsPublished { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }
    }
}
