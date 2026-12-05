using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    // Singleton page-content record (one row = the entire About Us page), matching the legacy
    // page structure: banner, our story, mission, vision, 4 generic stat blocks, video, and two
    // leadership ("master mind") bios.
    [Table("about_us")]
    public class AboutUs : BaseEntity
    {
        [Required]
        [Column("page_title_en")]
        [JsonPropertyName("page_title_en")]
        [MaxLength(500)]
        public string PageTitleEn { get; set; } = string.Empty;

        [Column("page_title_bn")]
        [JsonPropertyName("page_title_bn")]
        [MaxLength(500)]
        public string? PageTitleBn { get; set; }

        [Column("page_banner_image")]
        [JsonPropertyName("page_banner_image")]
        [MaxLength(500)]
        public string? PageBannerImage { get; set; }

        [Column("our_story_title_en")]
        [JsonPropertyName("our_story_title_en")]
        [MaxLength(255)]
        public string? OurStoryTitleEn { get; set; }

        [Column("our_story_title_bn")]
        [JsonPropertyName("our_story_title_bn")]
        [MaxLength(255)]
        public string? OurStoryTitleBn { get; set; }

        [Column("our_story_en")]
        [JsonPropertyName("our_story_en")]
        public string? OurStoryEn { get; set; }

        [Column("our_story_bn")]
        [JsonPropertyName("our_story_bn")]
        public string? OurStoryBn { get; set; }

        [Column("our_story_image")]
        [JsonPropertyName("our_story_image")]
        [MaxLength(500)]
        public string? OurStoryImage { get; set; }

        [Column("mission_title_en")]
        [JsonPropertyName("mission_title_en")]
        [MaxLength(255)]
        public string? MissionTitleEn { get; set; }

        [Column("mission_title_bn")]
        [JsonPropertyName("mission_title_bn")]
        [MaxLength(255)]
        public string? MissionTitleBn { get; set; }

        [Column("mission_en")]
        [JsonPropertyName("mission_en")]
        public string? MissionEn { get; set; }

        [Column("mission_bn")]
        [JsonPropertyName("mission_bn")]
        public string? MissionBn { get; set; }

        [Column("mission_image")]
        [JsonPropertyName("mission_image")]
        [MaxLength(500)]
        public string? MissionImage { get; set; }

        [Column("vision_title_en")]
        [JsonPropertyName("vision_title_en")]
        [MaxLength(255)]
        public string? VisionTitleEn { get; set; }

        [Column("vision_title_bn")]
        [JsonPropertyName("vision_title_bn")]
        [MaxLength(255)]
        public string? VisionTitleBn { get; set; }

        [Column("vision_en")]
        [JsonPropertyName("vision_en")]
        public string? VisionEn { get; set; }

        [Column("vision_bn")]
        [JsonPropertyName("vision_bn")]
        public string? VisionBn { get; set; }

        [Column("vision_image")]
        [JsonPropertyName("vision_image")]
        [MaxLength(500)]
        public string? VisionImage { get; set; }

        [Column("video_link")]
        [JsonPropertyName("video_link")]
        [MaxLength(1000)]
        public string? VideoLink { get; set; }

        // Section heading shown above the aggregated Why Us block on the public About Us page
        // (the actual Why Us content lives in the separate WhyUs entity).
        [Column("why_us_title_en")]
        [JsonPropertyName("why_us_title_en")]
        [MaxLength(255)]
        public string? WhyUsTitleEn { get; set; }

        [Column("why_us_title_bn")]
        [JsonPropertyName("why_us_title_bn")]
        [MaxLength(255)]
        public string? WhyUsTitleBn { get; set; }

        // Section heading shown above the aggregated Gallery block (content lives in GalleryAlbum/AboutUsGallery).
        [Column("gallery_title_en")]
        [JsonPropertyName("gallery_title_en")]
        [MaxLength(255)]
        public string? GalleryTitleEn { get; set; }

        [Column("gallery_title_bn")]
        [JsonPropertyName("gallery_title_bn")]
        [MaxLength(255)]
        public string? GalleryTitleBn { get; set; }

        // Four generic "stat" blocks (e.g. "10+ Years Experience").
        [Column("data_title1_en")]
        [JsonPropertyName("data_title1_en")]
        [MaxLength(255)]
        public string? DataTitle1En { get; set; }
        [Column("data_title1_bn")]
        [JsonPropertyName("data_title1_bn")]
        [MaxLength(255)]
        public string? DataTitle1Bn { get; set; }
        [Column("data1_en")]
        [JsonPropertyName("data1_en")]
        [MaxLength(255)]
        public string? Data1En { get; set; }
        [Column("data1_bn")]
        [JsonPropertyName("data1_bn")]
        [MaxLength(255)]
        public string? Data1Bn { get; set; }

        [Column("data_title2_en")]
        [JsonPropertyName("data_title2_en")]
        [MaxLength(255)]
        public string? DataTitle2En { get; set; }
        [Column("data_title2_bn")]
        [JsonPropertyName("data_title2_bn")]
        [MaxLength(255)]
        public string? DataTitle2Bn { get; set; }
        [Column("data2_en")]
        [JsonPropertyName("data2_en")]
        [MaxLength(255)]
        public string? Data2En { get; set; }
        [Column("data2_bn")]
        [JsonPropertyName("data2_bn")]
        [MaxLength(255)]
        public string? Data2Bn { get; set; }

        [Column("data_title3_en")]
        [JsonPropertyName("data_title3_en")]
        [MaxLength(255)]
        public string? DataTitle3En { get; set; }
        [Column("data_title3_bn")]
        [JsonPropertyName("data_title3_bn")]
        [MaxLength(255)]
        public string? DataTitle3Bn { get; set; }
        [Column("data3_en")]
        [JsonPropertyName("data3_en")]
        [MaxLength(255)]
        public string? Data3En { get; set; }
        [Column("data3_bn")]
        [JsonPropertyName("data3_bn")]
        [MaxLength(255)]
        public string? Data3Bn { get; set; }

        [Column("data_title4_en")]
        [JsonPropertyName("data_title4_en")]
        [MaxLength(255)]
        public string? DataTitle4En { get; set; }
        [Column("data_title4_bn")]
        [JsonPropertyName("data_title4_bn")]
        [MaxLength(255)]
        public string? DataTitle4Bn { get; set; }
        [Column("data4_en")]
        [JsonPropertyName("data4_en")]
        [MaxLength(255)]
        public string? Data4En { get; set; }
        [Column("data4_bn")]
        [JsonPropertyName("data4_bn")]
        [MaxLength(255)]
        public string? Data4Bn { get; set; }

        // Leadership bio #1
        [Column("master_mind_title_en")]
        [JsonPropertyName("master_mind_title_en")]
        [MaxLength(255)]
        public string? MasterMindTitleEn { get; set; }
        [Column("master_mind_title_bn")]
        [JsonPropertyName("master_mind_title_bn")]
        [MaxLength(255)]
        public string? MasterMindTitleBn { get; set; }
        [Column("master_mind_name_en")]
        [JsonPropertyName("master_mind_name_en")]
        [MaxLength(255)]
        public string? MasterMindNameEn { get; set; }
        [Column("master_mind_name_bn")]
        [JsonPropertyName("master_mind_name_bn")]
        [MaxLength(255)]
        public string? MasterMindNameBn { get; set; }
        [Column("master_mind_designation_en")]
        [JsonPropertyName("master_mind_designation_en")]
        [MaxLength(255)]
        public string? MasterMindDesignationEn { get; set; }
        [Column("master_mind_designation_bn")]
        [JsonPropertyName("master_mind_designation_bn")]
        [MaxLength(255)]
        public string? MasterMindDesignationBn { get; set; }
        [Column("master_mind_text_en")]
        [JsonPropertyName("master_mind_text_en")]
        public string? MasterMindTextEn { get; set; }
        [Column("master_mind_text_bn")]
        [JsonPropertyName("master_mind_text_bn")]
        public string? MasterMindTextBn { get; set; }
        [Column("master_mind_image")]
        [JsonPropertyName("master_mind_image")]
        [MaxLength(500)]
        public string? MasterMindImage { get; set; }

        // Leadership bio #2
        [Column("second_master_mind_title_en")]
        [JsonPropertyName("second_master_mind_title_en")]
        [MaxLength(255)]
        public string? SecondMasterMindTitleEn { get; set; }
        [Column("second_master_mind_title_bn")]
        [JsonPropertyName("second_master_mind_title_bn")]
        [MaxLength(255)]
        public string? SecondMasterMindTitleBn { get; set; }
        [Column("second_master_mind_name_en")]
        [JsonPropertyName("second_master_mind_name_en")]
        [MaxLength(255)]
        public string? SecondMasterMindNameEn { get; set; }
        [Column("second_master_mind_name_bn")]
        [JsonPropertyName("second_master_mind_name_bn")]
        [MaxLength(255)]
        public string? SecondMasterMindNameBn { get; set; }
        [Column("second_master_mind_designation_en")]
        [JsonPropertyName("second_master_mind_designation_en")]
        [MaxLength(255)]
        public string? SecondMasterMindDesignationEn { get; set; }
        [Column("second_master_mind_designation_bn")]
        [JsonPropertyName("second_master_mind_designation_bn")]
        [MaxLength(255)]
        public string? SecondMasterMindDesignationBn { get; set; }
        [Column("second_master_mind_text_en")]
        [JsonPropertyName("second_master_mind_text_en")]
        public string? SecondMasterMindTextEn { get; set; }
        [Column("second_master_mind_text_bn")]
        [JsonPropertyName("second_master_mind_text_bn")]
        public string? SecondMasterMindTextBn { get; set; }
        [Column("second_master_mind_image")]
        [JsonPropertyName("second_master_mind_image")]
        [MaxLength(500)]
        public string? SecondMasterMindImage { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
