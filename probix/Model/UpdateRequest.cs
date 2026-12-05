using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model
{
    public class UpdateRequest
    {
        [Key]
        [Required]
        [JsonPropertyName("id")]
        public int Id { get; set; }
    }
}
