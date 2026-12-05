using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("blog_posts")]
    public class BlogPost : BaseEntity
    {
        [Required]
        [Column("title_en")]
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string TitleEn { get; set; } = string.Empty;

        [Column("title_bn")]
        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [Column("slug")]
        [JsonPropertyName("slug")]
        [MaxLength(500)]
        public string? Slug { get; set; }

        [Column("content_en")]
        [JsonPropertyName("content_en")]
        public string? ContentEn { get; set; }

        [Column("content_bn")]
        [JsonPropertyName("content_bn")]
        public string? ContentBn { get; set; }

        [Column("category_id")]
        [JsonPropertyName("category_id")]
        public int CategoryId { get; set; }

        [Column("author_name")]
        [JsonPropertyName("author_name")]
        [MaxLength(255)]
        public string? AuthorName { get; set; }

        [Column("image_url")]
        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [Column("meta_description")]
        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }

        [Column("views")]
        [JsonPropertyName("views")]
        public int Views { get; set; } = 0;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;

        /// Short teaser shown on cards and in search results; the website falls back to the first words of the article when empty.
        [Column("excerpt_en")]
        [JsonPropertyName("excerpt_en")]
        [MaxLength(500)]
        public string? ExcerptEn { get; set; }

        [Column("excerpt_bn")]
        [JsonPropertyName("excerpt_bn")]
        [MaxLength(500)]
        public string? ExcerptBn { get; set; }

        /// Comma separated tags (e.g. "bashundhara, flat, legal").
        [Column("tags")]
        [JsonPropertyName("tags")]
        [MaxLength(300)]
        public string? Tags { get; set; }

        /// One featured post (the newest featured one) is shown as the big card on top of the blog page.
        [Column("featured")]
        [JsonPropertyName("featured")]
        public bool Featured { get; set; }

        /// Estimated minutes to read; computed from the word count when empty.
        [Column("reading_minutes")]
        [JsonPropertyName("reading_minutes")]
        public int? ReadingMinutes { get; set; }

        /// Unix milliseconds. A post is public from this moment on (null = from creation), so staff can schedule posts.
        [Column("published_at")]
        [JsonPropertyName("published_at")]
        public long? PublishedAt { get; set; }

        [Column("seo_title")]
        [JsonPropertyName("seo_title")]
        [MaxLength(200)]
        public string? SeoTitle { get; set; }
    }
}
