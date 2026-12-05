using Microsoft.AspNetCore.Mvc;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Product
{
    public class ProductFollowUpCompletedRequest
    {
        [Key]
        [Required]
        [FromForm(Name = "id")]
        public int Id { get; set; }

        [Required]
        [FromForm(Name = "completed_note")]
        public string? CompletedNote { get; set; }

        [FromForm(Name = "property_ids")]
        public List<int> PropertyIds { get; set; } = new();

        [FromForm(Name = "file")]
        public IFormFile? File { get; set; }
    }
}
