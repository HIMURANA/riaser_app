using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    /// One section of a public page (home, projects, about, ...): whether it shows, where it sits and its heading texts.
    /// Unique per (page_key, section_key). The website falls back to its built-in copy for a section that has no row.
    [Table("site_sections")]
    public class SiteSection : BaseEntity
    {
        [Required, MaxLength(40)] [Column("page_key")] [JsonPropertyName("page_key")] public string PageKey { get; set; } = "home";
        [Required, MaxLength(60)] [Column("section_key")] [JsonPropertyName("section_key")] public string SectionKey { get; set; } = string.Empty;
        [Column("enabled")] [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
        [Column("serial_no")] [JsonPropertyName("serial_no")] public int SerialNo { get; set; } = 1;
        [MaxLength(200)] [Column("eyebrow_en")] [JsonPropertyName("eyebrow_en")] public string? EyebrowEn { get; set; }
        [MaxLength(200)] [Column("eyebrow_bn")] [JsonPropertyName("eyebrow_bn")] public string? EyebrowBn { get; set; }
        [MaxLength(300)] [Column("title_en")] [JsonPropertyName("title_en")] public string? TitleEn { get; set; }
        [MaxLength(300)] [Column("title_bn")] [JsonPropertyName("title_bn")] public string? TitleBn { get; set; }
        [MaxLength(1000)] [Column("subtitle_en")] [JsonPropertyName("subtitle_en")] public string? SubtitleEn { get; set; }
        [MaxLength(1000)] [Column("subtitle_bn")] [JsonPropertyName("subtitle_bn")] public string? SubtitleBn { get; set; }
        [MaxLength(120)] [Column("cta_label_en")] [JsonPropertyName("cta_label_en")] public string? CtaLabelEn { get; set; }
        [MaxLength(120)] [Column("cta_label_bn")] [JsonPropertyName("cta_label_bn")] public string? CtaLabelBn { get; set; }
        [MaxLength(500)] [Column("cta_url")] [JsonPropertyName("cta_url")] public string? CtaUrl { get; set; }
    }

    /// A card / step / counter / pillar inside a section (generic content block, one admin screen for all pages).
    [Table("site_blocks")]
    public class SiteBlock : BaseEntity
    {
        [Required, MaxLength(40)] [Column("page_key")] [JsonPropertyName("page_key")] public string PageKey { get; set; } = "home";
        [Required, MaxLength(60)] [Column("section_key")] [JsonPropertyName("section_key")] public string SectionKey { get; set; } = string.Empty;
        [Column("serial_no")] [JsonPropertyName("serial_no")] public int SerialNo { get; set; } = 1;
        [Column("status")] [JsonPropertyName("status")] public bool Status { get; set; } = true;
        [MaxLength(300)] [Column("title_en")] [JsonPropertyName("title_en")] public string? TitleEn { get; set; }
        [MaxLength(300)] [Column("title_bn")] [JsonPropertyName("title_bn")] public string? TitleBn { get; set; }
        [MaxLength(1000)] [Column("subtitle_en")] [JsonPropertyName("subtitle_en")] public string? SubtitleEn { get; set; }
        [MaxLength(1000)] [Column("subtitle_bn")] [JsonPropertyName("subtitle_bn")] public string? SubtitleBn { get; set; }
        [Column("body_en")] [JsonPropertyName("body_en")] public string? BodyEn { get; set; }
        [Column("body_bn")] [JsonPropertyName("body_bn")] public string? BodyBn { get; set; }
        /// A lucide icon name (e.g. "shield-check"); the website maps it, unknown names fall back to a generic icon.
        [MaxLength(60)] [Column("icon")] [JsonPropertyName("icon")] public string? Icon { get; set; }
        [MaxLength(500)] [Column("image")] [JsonPropertyName("image")] public string? Image { get; set; }
        [MaxLength(500)] [Column("link_url")] [JsonPropertyName("link_url")] public string? LinkUrl { get; set; }
        [MaxLength(120)] [Column("cta_en")] [JsonPropertyName("cta_en")] public string? CtaEn { get; set; }
        [MaxLength(120)] [Column("cta_bn")] [JsonPropertyName("cta_bn")] public string? CtaBn { get; set; }
        /// A number or short text (counters, prices, durations).
        [MaxLength(60)] [Column("value")] [JsonPropertyName("value")] public string? Value { get; set; }
        [Column("extra_json")] [JsonPropertyName("extra_json")] public string? ExtraJson { get; set; }
    }

    /// An area promoted on the home page ("Properties by area"). Featured areas get a special card with a property carousel.
    [Table("area_highlights")]
    public class AreaHighlight : BaseEntity
    {
        /// Master-data area id used to find the area's listings (0 = no listings link).
        [Column("area_id")] [JsonPropertyName("area_id")] public int AreaId { get; set; }
        [Required, MaxLength(150)] [Column("name_en")] [JsonPropertyName("name_en")] public string NameEn { get; set; } = string.Empty;
        [MaxLength(150)] [Column("name_bn")] [JsonPropertyName("name_bn")] public string? NameBn { get; set; }
        [MaxLength(150)] [Column("slug")] [JsonPropertyName("slug")] public string? Slug { get; set; }
        [MaxLength(300)] [Column("tagline_en")] [JsonPropertyName("tagline_en")] public string? TaglineEn { get; set; }
        [MaxLength(300)] [Column("tagline_bn")] [JsonPropertyName("tagline_bn")] public string? TaglineBn { get; set; }
        [MaxLength(500)] [Column("image")] [JsonPropertyName("image")] public string? Image { get; set; }
        [Column("is_featured")] [JsonPropertyName("is_featured")] public bool IsFeatured { get; set; }
        [Column("serial_no")] [JsonPropertyName("serial_no")] public int SerialNo { get; set; } = 1;
        [Column("status")] [JsonPropertyName("status")] public bool Status { get; set; } = true;
    }

    /// Marks a published property for a home-page collection: hot, urgent or exclusive.
    [Table("property_tags")]
    public class PropertyTag : BaseEntity
    {
        public const string Hot = "hot", Urgent = "urgent", Exclusive = "exclusive";
        public static readonly string[] All = { Hot, Urgent, Exclusive };

        /// The public Property ID shown to visitors, e.g. "PI 690".
        [Required, MaxLength(40)] [Column("property_id")] [JsonPropertyName("property_id")] public string PropertyId { get; set; } = string.Empty;
        [Required, MaxLength(20)] [Column("tag")] [JsonPropertyName("tag")] public string Tag { get; set; } = Exclusive;
        [Column("serial_no")] [JsonPropertyName("serial_no")] public int SerialNo { get; set; } = 1;
        /// Optional end of the promotion (unix ms); after it the tag is ignored.
        [Column("ends_at")] [JsonPropertyName("ends_at")] public long? EndsAt { get; set; }
        [Column("status")] [JsonPropertyName("status")] public bool Status { get; set; } = true;
    }

    /// A customer quote shown on the home page.
    [Table("testimonials")]
    public class Testimonial : BaseEntity
    {
        [Required, MaxLength(150)] [Column("name")] [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [MaxLength(200)] [Column("role_en")] [JsonPropertyName("role_en")] public string? RoleEn { get; set; }
        [MaxLength(200)] [Column("role_bn")] [JsonPropertyName("role_bn")] public string? RoleBn { get; set; }
        [MaxLength(500)] [Column("avatar")] [JsonPropertyName("avatar")] public string? Avatar { get; set; }
        [Column("quote_en")] [JsonPropertyName("quote_en")] public string? QuoteEn { get; set; }
        [Column("quote_bn")] [JsonPropertyName("quote_bn")] public string? QuoteBn { get; set; }
        [Column("rating")] [JsonPropertyName("rating")] public int Rating { get; set; } = 5;
        /// Where the review came from: "facebook", "google", "direct"...
        [MaxLength(40)] [Column("source")] [JsonPropertyName("source")] public string? Source { get; set; }
        [Column("serial_no")] [JsonPropertyName("serial_no")] public int SerialNo { get; set; } = 1;
        [Column("status")] [JsonPropertyName("status")] public bool Status { get; set; } = true;
    }
}
