using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("guide_lists")]
    public class GuideList : BaseEntity
    {
        [Required]
        [Column("title_en")]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = string.Empty;

        [Column("title_bn")]
        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [Column("slug")]
        [JsonPropertyName("slug")]
        [MaxLength(255)]
        public string? Slug { get; set; }

        [Column("thumbnail")]
        [JsonPropertyName("thumbnail")]
        [MaxLength(500)]
        public string? Thumbnail { get; set; }

        [Column("banner")]
        [JsonPropertyName("banner")]
        [MaxLength(500)]
        public string? Banner { get; set; }


        [Column("intro_en")]
        [JsonPropertyName("intro_en")]
        [MaxLength(1000)]
        public string? IntroEn { get; set; }

        [Column("intro_bn")]
        [JsonPropertyName("intro_bn")]
        [MaxLength(1000)]
        public string? IntroBn { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
