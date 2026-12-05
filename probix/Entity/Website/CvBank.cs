using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("cv_banks")]
    public class CvBank : BaseEntity
    {
        [Required]
        [Column("name")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("email")]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [Column("phone")]
        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [Column("cv_file_url")]
        [JsonPropertyName("cv_file_url")]
        [MaxLength(500)]
        public string? CvFileUrl { get; set; }

        [Column("cover_letter")]
        [JsonPropertyName("cover_letter")]
        public string? CoverLetter { get; set; }

        [Column("applied_position")]
        [JsonPropertyName("applied_position")]
        [MaxLength(255)]
        public string? AppliedPosition { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
