using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Website;

namespace ProBix.Data.Seeders
{
    /// Seeds the Company pages (About us, Career, Contact) from the old site's data (SeedFiles/company-legacy.json, exported with
    /// tools/legacy-import/export-company.mjs): the About Us record, Why Us, Our Team, the gallery, the career banner + core values and the
    /// contact address. Each part is added only when its table is empty, so staff edits are never overwritten. Images stay on the old server
    /// as absolute URLs. Nothing is invented: the contact page only gets the old address and the company phone from site config.
    public class CompanyContentSeeder
    {
        private const string Files = "https://propertyindexbd.com/property-index-back-end/public/uploads/";
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        public CompanyContentSeeder(AppDbContext db, IConfiguration config) { _db = db; _config = config; }

        private static string? S(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString()!.Trim() : null;
        private static string? Img(JsonElement e, string name) => S(e, name) is { } f ? (f.StartsWith("http") ? f : Files + f) : null;
        private static JsonElement Get(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : default;

        public async Task SeedAsync()
        {
            var path = new[] { Path.Combine(AppContext.BaseDirectory, "Data", "Seeders", "SeedFiles", "company-legacy.json"), Path.Combine(Directory.GetCurrentDirectory(), "Data", "Seeders", "SeedFiles", "company-legacy.json") }.FirstOrDefault(File.Exists);
            if (path == null) return;
            var by = await _db.Users.AsNoTracking().Where(u => u.IsSuper == true).Select(u => u.Id).FirstOrDefaultAsync();
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var root = doc.RootElement;
            var about = Get(root, "about");
            await SeedAboutAsync(by, about);
            await SeedContactAsync(by, Get(Get(root, "contact"), "contactPage"));
            await SeedCareerAsync(by, Get(Get(root, "career"), "careerPage"));
            await SeedPrivacyAsync(by);
        }

        /// The old privacy policy (English; the old Bengali text was a placeholder, so Bengali falls back to English until staff add it).
        private async Task SeedPrivacyAsync(int by)
        {
            if (await _db.PrivacyPolicies.AnyAsync()) return;
            var path = new[] { Path.Combine(AppContext.BaseDirectory, "Data", "Seeders", "SeedFiles", "privacy-policy.json"), Path.Combine(Directory.GetCurrentDirectory(), "Data", "Seeders", "SeedFiles", "privacy-policy.json") }.FirstOrDefault(File.Exists);
            if (path == null) return;
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var en = S(doc.RootElement, "policy_en");
            if (en == null) return;
            var bn = S(doc.RootElement, "policy_bn");
            _db.PrivacyPolicies.Add(new PrivacyPolicy { CreatedBy = by, PolicyEn = en, PolicyBn = bn is { Length: > 100 } ? bn : null, Status = true });
            await _db.SaveChangesAsync();
        }

        private async Task SeedAboutAsync(int by, JsonElement about)
        {
            var p = Get(about, "aboutPage");
            if (p.ValueKind == JsonValueKind.Object && !await _db.AboutUs.AnyAsync())
            {
                _db.AboutUs.Add(new AboutUs
                {
                    CreatedBy = by, Status = true,
                    PageTitleEn = S(p, "page_title_en") ?? "About Us", PageTitleBn = S(p, "page_title_bn"), PageBannerImage = Img(p, "page_banner_image"),
                    // Our Story is intentionally not copied: the old record holds a paragraph about south-facing flats (a blog excerpt), not the company story. Staff write it in the admin.
                    MissionTitleEn = S(p, "mission_title_en"), MissionTitleBn = S(p, "mission_title_bn"), MissionEn = S(p, "mission_en"), MissionBn = S(p, "mission_bn"), MissionImage = Img(p, "mission_image"),
                    VisionTitleEn = S(p, "vision_title_en"), VisionTitleBn = S(p, "vision_title_bn"), VisionEn = S(p, "vision_en"), VisionBn = S(p, "vision_bn"), VisionImage = Img(p, "vision_image"),
                    VideoLink = S(p, "video_link"), WhyUsTitleEn = S(p, "why_us_title_en"), WhyUsTitleBn = S(p, "why_us_title_bn"), GalleryTitleEn = S(p, "gallery_title_en"), GalleryTitleBn = S(p, "gallery_title_bn"),
                    DataTitle1En = S(p, "data_title1_en"), DataTitle1Bn = S(p, "data_title1_bn"), Data1En = S(p, "data1_en"), Data1Bn = S(p, "data1_bn"),
                    DataTitle2En = S(p, "data_title2_en"), DataTitle2Bn = S(p, "data_title2_bn"), Data2En = S(p, "data2_en"), Data2Bn = S(p, "data2_bn"),
                    DataTitle3En = S(p, "data_title3_en"), DataTitle3Bn = S(p, "data_title3_bn"), Data3En = S(p, "data3_en"), Data3Bn = S(p, "data3_bn"),
                    DataTitle4En = S(p, "data_title4_en"), DataTitle4Bn = S(p, "data_title4_bn"), Data4En = S(p, "data4_en"), Data4Bn = S(p, "data4_bn"),
                    MasterMindTitleEn = S(p, "master_mind_title_en"), MasterMindTitleBn = S(p, "master_mind_title_bn"), MasterMindNameEn = S(p, "master_mind_name_en"), MasterMindNameBn = S(p, "master_mind_name_bn"),
                    MasterMindDesignationEn = S(p, "master_mind_designation_en"), MasterMindDesignationBn = S(p, "master_mind_designation_bn"), MasterMindTextEn = S(p, "master_mind_text_en"), MasterMindTextBn = S(p, "master_mind_text_bn"), MasterMindImage = Img(p, "master_mind_image"),
                    SecondMasterMindTitleEn = S(p, "second_master_mind_title_en"), SecondMasterMindTitleBn = S(p, "second_master_mind_title_bn"), SecondMasterMindNameEn = S(p, "second_master_mind_name_en"), SecondMasterMindNameBn = S(p, "second_master_mind_name_bn"),
                    SecondMasterMindDesignationEn = S(p, "second_master_mind_designation_en"), SecondMasterMindDesignationBn = S(p, "second_master_mind_designation_bn"), SecondMasterMindTextEn = S(p, "second_master_mind_text_en"), SecondMasterMindTextBn = S(p, "second_master_mind_text_bn"), SecondMasterMindImage = Img(p, "second_master_mind_image"),
                });
            }

            if (!await _db.WhyUs.AnyAsync() && Get(about, "whyUs").ValueKind == JsonValueKind.Array)
            {
                var n = 1;
                foreach (var w in Get(about, "whyUs").EnumerateArray())
                    _db.WhyUs.Add(new WhyUs { CreatedBy = by, TitleEn = S(w, "title_en") ?? "", TitleBn = S(w, "title_bn"), DescriptionEn = S(w, "description_en"), DescriptionBn = S(w, "description_bn"), Icon = Img(w, "image"), SerialNo = n++, Status = true });
            }

            if (!await _db.OurTeams.AnyAsync() && Get(about, "ourTeam").ValueKind == JsonValueKind.Array)
            {
                var n = 1;
                foreach (var t in Get(about, "ourTeam").EnumerateArray())
                    _db.OurTeams.Add(new OurTeam { CreatedBy = by, NameEn = S(t, "name_en") ?? "", DesignationEn = S(t, "designation_en"), ImageUrl = Img(t, "thumbnail"), SortOrder = n++, Status = true });
            }
            await _db.SaveChangesAsync();

            if (!await _db.GalleryAlbums.AnyAsync() && Get(about, "gallery").ValueKind == JsonValueKind.Array)
            {
                var n = 1;
                foreach (var a in Get(about, "gallery").EnumerateArray())
                {
                    var album = new GalleryAlbum { CreatedBy = by, NameEn = S(a, "title_en") ?? "Gallery", NameBn = S(a, "title_bn"), Slug = S(a, "slug"), SerialNo = n++, Homepage = true, Status = true };
                    _db.GalleryAlbums.Add(album);
                    await _db.SaveChangesAsync();
                    var i = 1;
                    if (Get(a, "album").ValueKind == JsonValueKind.Array)
                        foreach (var g in Get(a, "album").EnumerateArray())
                            if (Img(g, "image") is { } url) _db.AboutUsGalleries.Add(new AboutUsGallery { CreatedBy = by, AlbumId = album.Id, TitleEn = S(g, "title_en"), TitleBn = S(g, "title_bn"), Slug = S(g, "slug"), ImageUrl = url, SerialNo = i++, Status = true });
                    await _db.SaveChangesAsync();
                }
            }
        }

        private async Task SeedContactAsync(int by, JsonElement p)
        {
            if (await _db.ContactPages.AnyAsync()) return;
            _db.ContactPages.Add(new ContactPage
            {
                CreatedBy = by, Status = true, TitleEn = "Contact us", TitleBn = "যোগাযোগ করুন",
                AddressEn = S(p, "address_en"), AddressBn = S(p, "address_bn"), Phone = _config["Company:Phone"] ?? "01619-913922",
            });
            await _db.SaveChangesAsync();
        }

        private async Task SeedCareerAsync(int by, JsonElement p)
        {
            if (!await _db.CareerPages.AnyAsync())
            {
                _db.CareerPages.Add(new CareerPage
                {
                    CreatedBy = by, Status = true,
                    TitleEn = "Turn your Passion into your Profession", TitleBn = "আপনার প্যাশন চালু আপনার পেশায়",
                    DescriptionEn = "We are always looking for exceptional candidates who want to be part of our dynamic, fast-paced organization.",
                    DescriptionBn = "আমরা সবসময় এমন অসাধারণ প্রার্থী খুঁজি যারা আমাদের গতিশীল প্রতিষ্ঠানের অংশ হতে চান।",
                    BannerImage = Img(p, "banner_image"),
                });
            }
            if (!await _db.SiteBlocks.AnyAsync(b => b.PageKey == "career" && b.SectionKey == "core_values") && S(p, "core_value_en") is { } html)
            {
                _db.SiteBlocks.Add(new SiteBlock
                {
                    CreatedBy = by, PageKey = "career", SectionKey = "core_values", SerialNo = 1, Status = true,
                    TitleEn = "Our core values", TitleBn = "আমাদের মূল্যবোধ", BodyEn = html, BodyBn = S(p, "core_value_bn") ?? html, Image = Img(p, "core_value_image"),
                });
            }
            await _db.SaveChangesAsync();
        }
    }
}
