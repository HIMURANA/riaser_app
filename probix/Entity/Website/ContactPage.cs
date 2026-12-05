using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("contact_pages")]
    public class ContactPage : BaseEntity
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

        [Column("address_en")]
        [JsonPropertyName("address_en")]
        public string? AddressEn { get; set; }

        [Column("address_bn")]
        [JsonPropertyName("address_bn")]
        public string? AddressBn { get; set; }

        [Column("phone")]
        [JsonPropertyName("phone")]
        [MaxLength(100)]
        public string? Phone { get; set; }

        [Column("email")]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [Column("map_url")]
        [JsonPropertyName("map_url")]
        [MaxLength(1000)]
        public string? MapUrl { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
