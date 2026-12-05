using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("how_it_works")]
    public class HowItWork : BaseEntity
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

        [Column("icon_image")]
        [JsonPropertyName("icon_image")]
        [MaxLength(500)]
        public string? IconImage { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
