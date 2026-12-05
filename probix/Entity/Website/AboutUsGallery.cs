using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("about_us_galleries")]
    public class AboutUsGallery : BaseEntity
    {
        [Column("album_id")]
        [JsonPropertyName("album_id")]
        public int AlbumId { get; set; }

        [Column("title_en")]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string? TitleEn { get; set; }

        [Column("title_bn")]
        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [Column("slug")]
        [JsonPropertyName("slug")]
        [MaxLength(255)]
        public string? Slug { get; set; }

        [Required]
        [Column("image_url")]
        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string ImageUrl { get; set; } = string.Empty;

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
