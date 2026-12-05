using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("interior_informations")]
    public class InteriorInfo : BaseEntity
    {
        [Required]
        [Column("interior_id")]
        [JsonPropertyName("interior_id")]
        public int InteriorId { get; set; }

        [Required]
        [Column("title_en")]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = string.Empty;

        [Column("title_bn")]
        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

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

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
