using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    /// Company-wide details of the public website (footer, advisor line, social links). One row; the website falls back to its
    /// built-in values for anything left empty. Lists are JSON arrays, edited as repeating rows in the admin:
    ///   phones_json  [{ "label": "Sales", "number": "+880 1619-913922" }]
    ///   socials_json [{ "id": "facebook", "label": "Facebook", "url": "https://..." }]  (id: facebook | youtube | instagram | linkedin | x | tiktok | whatsapp | telegram)
    ///   hours_json   [{ "days_en": "Sat - Thu", "days_bn": "...", "time_en": "10:00 - 19:00", "time_bn": "..." }]
    [Table("site_settings")]
    public class SiteSettings : BaseEntity
    {
        [MaxLength(150)] [Column("company_name_en")] [JsonPropertyName("company_name_en")] public string? CompanyNameEn { get; set; }
        [MaxLength(150)] [Column("company_name_bn")] [JsonPropertyName("company_name_bn")] public string? CompanyNameBn { get; set; }
        [MaxLength(500)] [Column("footer_about_en")] [JsonPropertyName("footer_about_en")] public string? FooterAboutEn { get; set; }
        [MaxLength(500)] [Column("footer_about_bn")] [JsonPropertyName("footer_about_bn")] public string? FooterAboutBn { get; set; }
        [MaxLength(300)] [Column("footer_tagline_en")] [JsonPropertyName("footer_tagline_en")] public string? FooterTaglineEn { get; set; }
        [MaxLength(300)] [Column("footer_tagline_bn")] [JsonPropertyName("footer_tagline_bn")] public string? FooterTaglineBn { get; set; }
        [Column("address_en")] [JsonPropertyName("address_en")] public string? AddressEn { get; set; }
        [Column("address_bn")] [JsonPropertyName("address_bn")] public string? AddressBn { get; set; }
        [MaxLength(255)] [Column("email")] [JsonPropertyName("email")] public string? Email { get; set; }
        /// The advisor line shown on every property and in the footer (digits, local format, e.g. 01619913922).
        [MaxLength(30)] [Column("advisor_phone")] [JsonPropertyName("advisor_phone")] public string? AdvisorPhone { get; set; }
        /// WhatsApp number; empty = same as the advisor phone.
        [MaxLength(30)] [Column("whatsapp_number")] [JsonPropertyName("whatsapp_number")] public string? WhatsappNumber { get; set; }
        [MaxLength(500)] [Column("map_url")] [JsonPropertyName("map_url")] public string? MapUrl { get; set; }
        [MaxLength(500)] [Column("logo")] [JsonPropertyName("logo")] public string? Logo { get; set; }
        [MaxLength(500)] [Column("default_og_image")] [JsonPropertyName("default_og_image")] public string? DefaultOgImage { get; set; }
        [Column("phones_json")] [JsonPropertyName("phones_json")] public string? PhonesJson { get; set; }
        [Column("socials_json")] [JsonPropertyName("socials_json")] public string? SocialsJson { get; set; }
        [Column("hours_json")] [JsonPropertyName("hours_json")] public string? HoursJson { get; set; }
    }

    /// One link of the header or footer menu. Two or three levels:
    ///   header: top item -> (menu) children -> (mega) leaves; footer: column heading (no link) -> links.
    /// A header top item with children whose own children exist renders as the wide mega panel, otherwise as a dropdown.
    [Table("nav_items")]
    public class NavItem : BaseEntity
    {
        public const string Header = "header", Footer = "footer";

        [Required, MaxLength(10)] [Column("location")] [JsonPropertyName("location")] public string Location { get; set; } = Header;
        [Column("parent_id")] [JsonPropertyName("parent_id")] public int? ParentId { get; set; }
        [Required, MaxLength(150)] [Column("label_en")] [JsonPropertyName("label_en")] public string LabelEn { get; set; } = string.Empty;
        [MaxLength(150)] [Column("label_bn")] [JsonPropertyName("label_bn")] public string? LabelBn { get; set; }
        [MaxLength(300)] [Column("description_en")] [JsonPropertyName("description_en")] public string? DescriptionEn { get; set; }
        [MaxLength(300)] [Column("description_bn")] [JsonPropertyName("description_bn")] public string? DescriptionBn { get; set; }
        /// Site path ("/blog", "/properties?purpose=buy") or an absolute URL. Empty for a heading that only groups children.
        [MaxLength(500)] [Column("href")] [JsonPropertyName("href")] public string? Href { get; set; }
        /// A website nav icon id (building, key, trees, hourglass, hardhat, badge, map, book, calculator, ruler, landmark, sofa, info, briefcase, mail, newspaper, plus, grid, home, store).
        [MaxLength(40)] [Column("icon")] [JsonPropertyName("icon")] public string? Icon { get; set; }
        [Column("new_tab")] [JsonPropertyName("new_tab")] public bool NewTab { get; set; }
        [Column("serial_no")] [JsonPropertyName("serial_no")] public int SerialNo { get; set; } = 1;
        [Column("status")] [JsonPropertyName("status")] public bool Status { get; set; } = true;
    }

    /// SEO + banner texts of one public page, keyed by page ("projects", "blog", "about", ...). Any empty field means
    /// "use the website's built-in text". Optional rich text intro shown under the banner of listing-style pages.
    [Table("page_meta")]
    public class PageMeta : BaseEntity
    {
        [Required, MaxLength(40)] [Column("page_key")] [JsonPropertyName("page_key")] public string PageKey { get; set; } = string.Empty;
        [MaxLength(200)] [Column("seo_title_en")] [JsonPropertyName("seo_title_en")] public string? SeoTitleEn { get; set; }
        [MaxLength(200)] [Column("seo_title_bn")] [JsonPropertyName("seo_title_bn")] public string? SeoTitleBn { get; set; }
        [MaxLength(500)] [Column("seo_description_en")] [JsonPropertyName("seo_description_en")] public string? SeoDescriptionEn { get; set; }
        [MaxLength(500)] [Column("seo_description_bn")] [JsonPropertyName("seo_description_bn")] public string? SeoDescriptionBn { get; set; }
        [MaxLength(500)] [Column("og_image")] [JsonPropertyName("og_image")] public string? OgImage { get; set; }
        [MaxLength(150)] [Column("eyebrow_en")] [JsonPropertyName("eyebrow_en")] public string? EyebrowEn { get; set; }
        [MaxLength(150)] [Column("eyebrow_bn")] [JsonPropertyName("eyebrow_bn")] public string? EyebrowBn { get; set; }
        [MaxLength(300)] [Column("title_en")] [JsonPropertyName("title_en")] public string? TitleEn { get; set; }
        [MaxLength(300)] [Column("title_bn")] [JsonPropertyName("title_bn")] public string? TitleBn { get; set; }
        [MaxLength(1000)] [Column("subtitle_en")] [JsonPropertyName("subtitle_en")] public string? SubtitleEn { get; set; }
        [MaxLength(1000)] [Column("subtitle_bn")] [JsonPropertyName("subtitle_bn")] public string? SubtitleBn { get; set; }
        /// Rich text (HTML, sanitised on the way out).
        [Column("intro_en")] [JsonPropertyName("intro_en")] public string? IntroEn { get; set; }
        [Column("intro_bn")] [JsonPropertyName("intro_bn")] public string? IntroBn { get; set; }
    }
}

namespace ProBix.Entity.Website
{
    /// A website text (a message of pindex-web's en / bn message files) that staff changed. Keyed by namespace + dotted key, e.g.
    /// ("Loan", "banksTitle"). The website merges these over its built-in texts for every page (server and client components), so any
    /// sentence of any page can be edited without a deployment. An empty value means "use the built-in text".
    [Table("text_overrides")]
    public class TextOverride : BaseEntity
    {
        [Required, MaxLength(60)] [Column("namespace")] [JsonPropertyName("namespace")] public string Namespace { get; set; } = string.Empty;
        [Required, MaxLength(200)] [Column("text_key")] [JsonPropertyName("text_key")] public string TextKey { get; set; } = string.Empty;
        [Column("value_en")] [JsonPropertyName("value_en")] public string? ValueEn { get; set; }
        [Column("value_bn")] [JsonPropertyName("value_bn")] public string? ValueBn { get; set; }
    }
}
