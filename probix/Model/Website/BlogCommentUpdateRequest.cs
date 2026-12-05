using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class BlogCommentUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
