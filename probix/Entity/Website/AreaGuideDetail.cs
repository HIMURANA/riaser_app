using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("area_guide_details")]
    public class AreaGuideDetail : BaseEntity
    {
        [Column("area_id")]
        [JsonPropertyName("area_id")]
        public int AreaId { get; set; }

        [Column("option_id")]
        [JsonPropertyName("option_id")]
        public int OptionId { get; set; }

        [Column("description_en")]
        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [Column("description_bn")]
        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [Column("image")]
        [JsonPropertyName("image")]
        [MaxLength(500)]
        public string? Image { get; set; }

        [Column("first_video_url")]
        [JsonPropertyName("first_video_url")]
        [MaxLength(500)]
        public string? FirstVideoUrl { get; set; }

        [Column("second_video_url")]
        [JsonPropertyName("second_video_url")]
        [MaxLength(500)]
        public string? SecondVideoUrl { get; set; }

        [Column("meta_description")]
        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
