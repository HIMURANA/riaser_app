using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("gallery_albums")]
    public class GalleryAlbum : BaseEntity
    {
        [Required]
        [Column("name_en")]
        [JsonPropertyName("name_en")]
        [MaxLength(255)]
        public string NameEn { get; set; } = string.Empty;

        [Column("name_bn")]
        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string? NameBn { get; set; }

        [Column("slug")]
        [JsonPropertyName("slug")]
        [MaxLength(255)]
        public string? Slug { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("homepage")]
        [JsonPropertyName("homepage")]
        public bool Homepage { get; set; } = true;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
