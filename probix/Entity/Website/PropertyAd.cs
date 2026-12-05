using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("property_ads")]
    public class PropertyAd : BaseEntity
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

        [Column("ad_type")]
        [JsonPropertyName("ad_type")]
        [MaxLength(50)]
        public string AdType { get; set; } = "banner";

        [Column("position")]
        [JsonPropertyName("position")]
        [MaxLength(50)]
        public string? Position { get; set; }

        [Column("image_url")]
        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [Column("link_url")]
        [JsonPropertyName("link_url")]
        [MaxLength(1000)]
        public string? LinkUrl { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
