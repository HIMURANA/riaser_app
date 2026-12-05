using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("blog_banners")]
    public class BlogBanner : BaseEntity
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

        [Column("description_en")]
        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [Column("description_bn")]
        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [Column("banner_image")]
        [JsonPropertyName("banner_image")]
        [MaxLength(500)]
        public string? BannerImage { get; set; }

        [Column("video_url")]
        [JsonPropertyName("video_url")]
        [MaxLength(1000)]
        public string? VideoUrl { get; set; }

        [Column("button_url")]
        [JsonPropertyName("button_url")]
        [MaxLength(1000)]
        public string? ButtonUrl { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
