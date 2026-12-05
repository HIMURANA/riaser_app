using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("interiors")]
    public class Interior : BaseEntity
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

        [Column("subtitle_en")]
        [JsonPropertyName("subtitle_en")]
        public string? SubtitleEn { get; set; }

        [Column("subtitle_bn")]
        [JsonPropertyName("subtitle_bn")]
        public string? SubtitleBn { get; set; }

        [Column("slug")]
        [JsonPropertyName("slug")]
        [MaxLength(255)]
        public string? Slug { get; set; }

        [Column("banner_image")]
        [JsonPropertyName("banner_image")]
        [MaxLength(500)]
        public string? BannerImage { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
