using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Website
{
    /// Home-page hero configuration (single row). Mode "video" plays one background video,
    /// mode "slider" cycles through the active <see cref="HeroSlide"/> images. Audit columns come from BaseEntity.
    [Table("hero_settings")]
    public class HeroSettings : BaseEntity
    {
        public const string PageHome = "home";
        public const string PageProperties = "properties";
        /// Every public page banner carries localized copy and either a background video or image slider.
        public static readonly string[] Pages = { PageHome, PageProperties, "projects", "area-guides", "property-guide", "loan-calculator", "land-calculator", "home-loan", "interior", "blog", "about", "career", "contact", "privacy", "add-property" };

        /// Which supported public page this banner belongs to (one row per page).
        [Required, MaxLength(30)]
        [Column("page_key")]
        public string PageKey { get; set; } = PageHome;

        public const string ModeVideo = "video";
        public const string ModeSlider = "slider";

        [Required, MaxLength(20)]
        [Column("mode")]
        public string Mode { get; set; } = ModeVideo;

        /// Uploaded file path relative to /uploads (e.g. website/abc.mp4)
        [MaxLength(500)]
        [Column("video_path")]
        public string? VideoPath { get; set; }

        /// Optional still shown while the video loads
        [MaxLength(500)]
        [Column("poster_path")]
        public string? PosterPath { get; set; }

        [Column("slide_interval_seconds")]
        public int SlideIntervalSeconds { get; set; } = 5;

        [MaxLength(200)] [Column("eyebrow_en")] public string? EyebrowEn { get; set; }
        [MaxLength(200)] [Column("eyebrow_bn")] public string? EyebrowBn { get; set; }

        [Required, MaxLength(300)] [Column("title_en")] public string TitleEn { get; set; } = string.Empty;
        [Required, MaxLength(300)] [Column("title_bn")] public string TitleBn { get; set; } = string.Empty;

        [Required, MaxLength(600)] [Column("subtitle_en")] public string SubtitleEn { get; set; } = string.Empty;
        [Required, MaxLength(600)] [Column("subtitle_bn")] public string SubtitleBn { get; set; } = string.Empty;
    }

    [Table("hero_slides")]
    public class HeroSlide : BaseEntity
    {
        [Required, MaxLength(30)]
        [Column("page_key")]
        public string PageKey { get; set; } = HeroSettings.PageHome;

        [Required, MaxLength(500)]
        [Column("image_path")]
        public string ImagePath { get; set; } = string.Empty;

        [MaxLength(300)] [Column("alt_en")] public string? AltEn { get; set; }
        [MaxLength(300)] [Column("alt_bn")] public string? AltBn { get; set; }

        [Column("serial_no")]
        public int SerialNo { get; set; } = 1;

        [Column("status")]
        public bool Status { get; set; } = true;
    }
}
