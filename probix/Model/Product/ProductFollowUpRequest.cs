using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Product
{
    public class ProductFollowUpRequest
    {
        [Required]
        [JsonPropertyName("property_id")]
        public int PropertyId { get; set; }

        [Required]
        [JsonPropertyName("follow_up_type")]
        public FollowUpType FollowUpType { get; set; }

        [Required]
        [JsonPropertyName("follow_up_date")]
        public long FollowUpDate { get; set; }

        [JsonPropertyName("remarks")]
        public string? Remarks { get; set; }

        // Picture & Video only: carried over to the linked shoot request (defaults: Medium, Both).
        [JsonPropertyName("media_priority")]
        public ProBix.Entity.Media.MediaPriority? MediaPriority { get; set; }

        [JsonPropertyName("media_shoot_type")]
        public ProBix.Entity.Media.MediaShootType? MediaShootType { get; set; }
    }
}
