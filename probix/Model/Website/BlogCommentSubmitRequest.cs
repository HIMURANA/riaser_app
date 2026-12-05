using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Public (anonymous) blog comment submission - field is "comments" (plural) to match the
    // legacy pindexwebsite payload, even though the stored/admin field is singular "comment".
    public class BlogCommentSubmitRequest
    {
        [Required]
        [JsonPropertyName("blog_id")]
        public int BlogId { get; set; }

        [Required]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("comments")]
        public string Comments { get; set; } = string.Empty;
    }
}
