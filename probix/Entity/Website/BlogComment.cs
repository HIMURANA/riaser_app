using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("blog_comments")]
    public class BlogComment : BaseEntity
    {
        [Column("blog_id")]
        [JsonPropertyName("blog_id")]
        public int BlogId { get; set; }

        [Column("name")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string? Name { get; set; }

        [Column("email")]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [Column("comment")]
        [JsonPropertyName("comment")]
        public string? Comment { get; set; }

        // Legacy default is '0' - comments are hidden until an admin approves them via BlogCommentController.
        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = false;
    }
}
