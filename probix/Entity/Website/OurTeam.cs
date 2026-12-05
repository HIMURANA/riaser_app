using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("our_teams")]
    public class OurTeam : BaseEntity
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

        [Column("designation_en")]
        [JsonPropertyName("designation_en")]
        [MaxLength(255)]
        public string? DesignationEn { get; set; }

        [Column("designation_bn")]
        [JsonPropertyName("designation_bn")]
        [MaxLength(255)]
        public string? DesignationBn { get; set; }

        [Column("department")]
        [JsonPropertyName("department")]
        [MaxLength(255)]
        public string? Department { get; set; }

        [Column("image_url")]
        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [Column("phone")]
        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [Column("email")]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [Column("facebook_url")]
        [JsonPropertyName("facebook_url")]
        [MaxLength(500)]
        public string? FacebookUrl { get; set; }

        [Column("linkedin_url")]
        [JsonPropertyName("linkedin_url")]
        [MaxLength(500)]
        public string? LinkedinUrl { get; set; }

        [Column("sort_order")]
        [JsonPropertyName("sort_order")]
        public int SortOrder { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
