using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model
{
    public class FileUploadRequest
    {
        [Required]
        [FromForm(Name = "property_id")]
        public int PropertyId { get; set; }

        [Required]
        [FromForm(Name = "file_type")]
        public FileType FileType { get; set; }

        [FromForm(Name = "sort")]
        public int? Sort { get; set; }

        [Required]
        [FromForm(Name = "files")]
        public IFormFile[]? Files { get; set; }
    }
}
