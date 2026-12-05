using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Employee
{
    [Table("education")]
    public class Education : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("level")]
        [JsonPropertyName("level")]
        public EEducationLevel Level { get; set; }

        [Column("board")]
        [JsonPropertyName("board")]
        public EEducationBoard? Board { get; set; }

        [Column("major_or_group")]
        [JsonPropertyName("major_or_group")]
        public string? MajorOrGroup { get; set; }

        [Column("institute_name")]
        [JsonPropertyName("institute_name")]
        public string? InstituteName { get; set; }

        [Column("year_of_passing")]
        [JsonPropertyName("year_of_passing")]
        public int? YearOfPassing { get; set; }

        [Column("result")]
        [JsonPropertyName("result")]
        public string? Result { get; set; }

        [Column("certificate_attachment")]
        [JsonPropertyName("certificate_attachment")]
        public string? CertificateAttachment { get; set; }

        [Column("additional_achievement")]
        [JsonPropertyName("additional_achievement")]
        public string? AdditionalAchievement { get; set; }

        [Column("additional_achievement_attachment")]
        [JsonPropertyName("additional_achievement_attachment")]
        public string? AdditionalAchievementAttachment { get; set; }

        [ForeignKey(nameof(UserId))]
        [JsonIgnore]
        public virtual User? User { get; set; }
    }
}
