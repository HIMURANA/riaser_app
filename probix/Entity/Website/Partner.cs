using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("partners")]
    public class Partner : BaseEntity
    {
        [Required]
        [Column("name")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("logo")]
        [JsonPropertyName("logo")]
        [MaxLength(500)]
        public string? Logo { get; set; }

        [Column("website_url")]
        [JsonPropertyName("website_url")]
        [MaxLength(500)]
        public string? WebsiteUrl { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
