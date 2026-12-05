using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("interior_faqs")]
    public class InteriorFaq : BaseEntity
    {
        [Required]
        [Column("interior_id")]
        [JsonPropertyName("interior_id")]
        public int InteriorId { get; set; }

        [Required]
        [Column("question_en")]
        [JsonPropertyName("question_en")]
        [MaxLength(1000)]
        public string QuestionEn { get; set; } = string.Empty;

        [Column("question_bn")]
        [JsonPropertyName("question_bn")]
        [MaxLength(1000)]
        public string? QuestionBn { get; set; }

        [Column("answer_en")]
        [JsonPropertyName("answer_en")]
        public string? AnswerEn { get; set; }

        [Column("answer_bn")]
        [JsonPropertyName("answer_bn")]
        public string? AnswerBn { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
