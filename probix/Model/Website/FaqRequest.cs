using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class FaqRequest
    {
        [Required]
        [JsonPropertyName("question_en")]
        [MaxLength(1000)]
        public string QuestionEn { get; set; } = string.Empty;

        [JsonPropertyName("question_bn")]
        [MaxLength(1000)]
        public string? QuestionBn { get; set; }

        [JsonPropertyName("answer_en")]
        public string? AnswerEn { get; set; }

        [JsonPropertyName("answer_bn")]
        public string? AnswerBn { get; set; }

        [JsonPropertyName("faq_type")]
        [MaxLength(100)]
        public string FaqType { get; set; } = "general";

        [JsonPropertyName("pages")]
        [MaxLength(200)]
        public string? Pages { get; set; }

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class FaqUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("question_en")]
        [MaxLength(1000)]
        public string? QuestionEn { get; set; }

        [JsonPropertyName("question_bn")]
        [MaxLength(1000)]
        public string? QuestionBn { get; set; }

        [JsonPropertyName("answer_en")]
        public string? AnswerEn { get; set; }

        [JsonPropertyName("answer_bn")]
        public string? AnswerBn { get; set; }

        [JsonPropertyName("faq_type")]
        [MaxLength(100)]
        public string? FaqType { get; set; }

        [JsonPropertyName("pages")]
        [MaxLength(200)]
        public string? Pages { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
