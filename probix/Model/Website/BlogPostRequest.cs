using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class BlogPostRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("content_en")]
        public string? ContentEn { get; set; }

        [JsonPropertyName("content_bn")]
        public string? ContentBn { get; set; }

        [Required]
        [JsonPropertyName("category_id")]
        public int CategoryId { get; set; }

        [JsonPropertyName("author_name")]
        [MaxLength(255)]
        public string? AuthorName { get; set; }

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;

        [JsonPropertyName("excerpt_en")]
        [MaxLength(500)]
        public string? ExcerptEn { get; set; }

        [JsonPropertyName("excerpt_bn")]
        [MaxLength(500)]
        public string? ExcerptBn { get; set; }

        [JsonPropertyName("tags")]
        [MaxLength(300)]
        public string? Tags { get; set; }

        [JsonPropertyName("featured")]
        public bool Featured { get; set; }

        [JsonPropertyName("reading_minutes")]
        public int? ReadingMinutes { get; set; }

        [JsonPropertyName("published_at")]
        public long? PublishedAt { get; set; }

        [JsonPropertyName("seo_title")]
        [MaxLength(200)]
        public string? SeoTitle { get; set; }
    }

    public class BlogPostUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("content_en")]
        public string? ContentEn { get; set; }

        [JsonPropertyName("content_bn")]
        public string? ContentBn { get; set; }

        [JsonPropertyName("category_id")]
        public int? CategoryId { get; set; }

        [JsonPropertyName("author_name")]
        [MaxLength(255)]
        public string? AuthorName { get; set; }

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }

        [JsonPropertyName("excerpt_en")]
        [MaxLength(500)]
        public string? ExcerptEn { get; set; }

        [JsonPropertyName("excerpt_bn")]
        [MaxLength(500)]
        public string? ExcerptBn { get; set; }

        [JsonPropertyName("tags")]
        [MaxLength(300)]
        public string? Tags { get; set; }

        [JsonPropertyName("featured")]
        public bool? Featured { get; set; }

        [JsonPropertyName("reading_minutes")]
        public int? ReadingMinutes { get; set; }

        [JsonPropertyName("published_at")]
        public long? PublishedAt { get; set; }

        [JsonPropertyName("seo_title")]
        [MaxLength(200)]
        public string? SeoTitle { get; set; }
    }
}
