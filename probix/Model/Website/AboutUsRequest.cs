using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Singleton content block (one row, no list/delete) — see AboutUs entity for the full field rationale.
    public class AboutUsRequest
    {
        [Required]
        [JsonPropertyName("page_title_en")]
        [MaxLength(500)]
        public string PageTitleEn { get; set; } = "About Us";

        [JsonPropertyName("page_title_bn")]
        public string? PageTitleBn { get; set; }

        [JsonPropertyName("page_banner_image")]
        public string? PageBannerImage { get; set; }

        [JsonPropertyName("our_story_title_en")]
        public string? OurStoryTitleEn { get; set; }
        [JsonPropertyName("our_story_title_bn")]
        public string? OurStoryTitleBn { get; set; }
        [JsonPropertyName("our_story_en")]
        public string? OurStoryEn { get; set; }
        [JsonPropertyName("our_story_bn")]
        public string? OurStoryBn { get; set; }
        [JsonPropertyName("our_story_image")]
        public string? OurStoryImage { get; set; }

        [JsonPropertyName("mission_title_en")]
        public string? MissionTitleEn { get; set; }
        [JsonPropertyName("mission_title_bn")]
        public string? MissionTitleBn { get; set; }
        [JsonPropertyName("mission_en")]
        public string? MissionEn { get; set; }
        [JsonPropertyName("mission_bn")]
        public string? MissionBn { get; set; }
        [JsonPropertyName("mission_image")]
        public string? MissionImage { get; set; }

        [JsonPropertyName("vision_title_en")]
        public string? VisionTitleEn { get; set; }
        [JsonPropertyName("vision_title_bn")]
        public string? VisionTitleBn { get; set; }
        [JsonPropertyName("vision_en")]
        public string? VisionEn { get; set; }
        [JsonPropertyName("vision_bn")]
        public string? VisionBn { get; set; }
        [JsonPropertyName("vision_image")]
        public string? VisionImage { get; set; }

        [JsonPropertyName("video_link")]
        public string? VideoLink { get; set; }

        [JsonPropertyName("why_us_title_en")] public string? WhyUsTitleEn { get; set; }
        [JsonPropertyName("why_us_title_bn")] public string? WhyUsTitleBn { get; set; }
        [JsonPropertyName("gallery_title_en")] public string? GalleryTitleEn { get; set; }
        [JsonPropertyName("gallery_title_bn")] public string? GalleryTitleBn { get; set; }

        [JsonPropertyName("data_title1_en")] public string? DataTitle1En { get; set; }
        [JsonPropertyName("data_title1_bn")] public string? DataTitle1Bn { get; set; }
        [JsonPropertyName("data1_en")] public string? Data1En { get; set; }
        [JsonPropertyName("data1_bn")] public string? Data1Bn { get; set; }

        [JsonPropertyName("data_title2_en")] public string? DataTitle2En { get; set; }
        [JsonPropertyName("data_title2_bn")] public string? DataTitle2Bn { get; set; }
        [JsonPropertyName("data2_en")] public string? Data2En { get; set; }
        [JsonPropertyName("data2_bn")] public string? Data2Bn { get; set; }

        [JsonPropertyName("data_title3_en")] public string? DataTitle3En { get; set; }
        [JsonPropertyName("data_title3_bn")] public string? DataTitle3Bn { get; set; }
        [JsonPropertyName("data3_en")] public string? Data3En { get; set; }
        [JsonPropertyName("data3_bn")] public string? Data3Bn { get; set; }

        [JsonPropertyName("data_title4_en")] public string? DataTitle4En { get; set; }
        [JsonPropertyName("data_title4_bn")] public string? DataTitle4Bn { get; set; }
        [JsonPropertyName("data4_en")] public string? Data4En { get; set; }
        [JsonPropertyName("data4_bn")] public string? Data4Bn { get; set; }

        [JsonPropertyName("master_mind_title_en")] public string? MasterMindTitleEn { get; set; }
        [JsonPropertyName("master_mind_title_bn")] public string? MasterMindTitleBn { get; set; }
        [JsonPropertyName("master_mind_name_en")] public string? MasterMindNameEn { get; set; }
        [JsonPropertyName("master_mind_name_bn")] public string? MasterMindNameBn { get; set; }
        [JsonPropertyName("master_mind_designation_en")] public string? MasterMindDesignationEn { get; set; }
        [JsonPropertyName("master_mind_designation_bn")] public string? MasterMindDesignationBn { get; set; }
        [JsonPropertyName("master_mind_text_en")] public string? MasterMindTextEn { get; set; }
        [JsonPropertyName("master_mind_text_bn")] public string? MasterMindTextBn { get; set; }
        [JsonPropertyName("master_mind_image")] public string? MasterMindImage { get; set; }

        [JsonPropertyName("second_master_mind_title_en")] public string? SecondMasterMindTitleEn { get; set; }
        [JsonPropertyName("second_master_mind_title_bn")] public string? SecondMasterMindTitleBn { get; set; }
        [JsonPropertyName("second_master_mind_name_en")] public string? SecondMasterMindNameEn { get; set; }
        [JsonPropertyName("second_master_mind_name_bn")] public string? SecondMasterMindNameBn { get; set; }
        [JsonPropertyName("second_master_mind_designation_en")] public string? SecondMasterMindDesignationEn { get; set; }
        [JsonPropertyName("second_master_mind_designation_bn")] public string? SecondMasterMindDesignationBn { get; set; }
        [JsonPropertyName("second_master_mind_text_en")] public string? SecondMasterMindTextEn { get; set; }
        [JsonPropertyName("second_master_mind_text_bn")] public string? SecondMasterMindTextBn { get; set; }
        [JsonPropertyName("second_master_mind_image")] public string? SecondMasterMindImage { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
