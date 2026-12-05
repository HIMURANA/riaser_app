using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("faqs")]
    public class Faq : BaseEntity
    {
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

        [Column("faq_type")]
        [JsonPropertyName("faq_type")]
        [MaxLength(100)]
        public string FaqType { get; set; } = "general";

        /// Where this FAQ is shown on the NEW public website: comma-separated page keys ("home", "properties"). Empty = not shown there
        /// (rows created before this column keep their old use, e.g. the legacy Add Property page).
        [Column("pages")]
        [JsonPropertyName("pages")]
        [MaxLength(200)]
        public string? Pages { get; set; }

        [Column("serial_no")]
        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
