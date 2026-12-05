using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("area_guide_lists")]
    public class AreaGuideList : BaseEntity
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

        [Column("meta_description")]
        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }


        [Column("tagline_en")]
        [JsonPropertyName("tagline_en")]
        [MaxLength(400)]
        public string? TaglineEn { get; set; }

        [Column("tagline_bn")]
        [JsonPropertyName("tagline_bn")]
        [MaxLength(400)]
        public string? TaglineBn { get; set; }

        /// Master-data area whose listings this guide links to (null = none).

        [Column("listing_area_id")]
        [JsonPropertyName("listing_area_id")]
        public int? ListingAreaId { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
