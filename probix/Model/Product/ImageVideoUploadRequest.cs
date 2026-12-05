using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;

namespace ProBix.Model.Product
{
    public class ImageVideoUploadRequest
    {
        [Required]
        [FromForm(Name = "property_id")]
        public int PropertyId { get; set; }

        // Not [Required] — in edit mode the user may keep all existing files
        // and send no new ones (only video URL changes, for example)
        [FromForm(Name = "files")]
        public IFormFile[] Files { get; set; } = Array.Empty<IFormFile>();

        [FromForm(Name = "file_types")]
        public FileType[] FileTypes { get; set; } = Array.Empty<FileType>();

        [FromForm(Name = "sorts")]
        public List<int?> Sorts { get; set; } = new();

        // Not [Required] — video URLs are optional
        [FromForm(Name = "vidoe_url1")]
        public string? vedioUrl1 { get; set; }

        [FromForm(Name = "vidoe_url2")]
        public string? vedioUrl2 { get; set; }

        [FromForm(Name = "vidoe_url3")]
        public string? vedioUrl3 { get; set; }

        // ── Existing filenames to KEEP (no re-upload, no CORS) ──────────────
        // Frontend sends these when the file has not been replaced by the user.
        // Backend uses them to decide which existing DB records to preserve.

        [FromForm(Name = "existing_thumbnail")]
        public string? ExistingThumbnail { get; set; }

        [FromForm(Name = "existing_floorplan")]
        public string? ExistingFloorPlan { get; set; }

        // Appending the same key multiple times in FormData → string[]
        // e.g. formData.append('existing_images', 'img1.jpg')
        //      formData.append('existing_images', 'img2.jpg')
        [FromForm(Name = "existing_images")]
        public string[] ExistingImages { get; set; } = Array.Empty<string>();
    }
}
