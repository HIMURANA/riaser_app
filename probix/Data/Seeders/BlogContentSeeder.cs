using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Website;
using ProBix.Service;

namespace ProBix.Data.Seeders
{
    /// Seeds the blog categories and the 9 posts of the old site from SeedFiles/blog-posts.json (exported with tools/legacy-import/export-blog.mjs)
    /// when there are no posts yet. Idempotent; never overwrites staff edits. Images stay on the old server as absolute URLs.
    public class BlogContentSeeder
    {
        private readonly AppDbContext _db;
        public BlogContentSeeder(AppDbContext db) => _db = db;

        private static string S(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

        public async Task SeedAsync()
        {
            if (await _db.BlogPosts.AnyAsync()) return;
            var path = new[] { Path.Combine(AppContext.BaseDirectory, "Data", "Seeders", "SeedFiles", "blog-posts.json"), Path.Combine(Directory.GetCurrentDirectory(), "Data", "Seeders", "SeedFiles", "blog-posts.json") }.FirstOrDefault(File.Exists);
            if (path == null) return;
            var by = await _db.Users.AsNoTracking().Where(u => u.IsSuper == true).Select(u => u.Id).FirstOrDefaultAsync();
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));

            var cats = new Dictionary<string, int>();
            foreach (var c in doc.RootElement.GetProperty("categories").EnumerateArray())
            {
                var slug = S(c, "slug");
                var existing = await _db.BlogCategories.FirstOrDefaultAsync(x => x.Slug == slug);
                if (existing == null)
                {
                    existing = new BlogCategory { CreatedBy = by, NameEn = S(c, "name_en"), NameBn = S(c, "name_bn"), Slug = slug, SerialNo = c.TryGetProperty("serial", out var sn) ? sn.GetInt32() : 1, Status = true };
                    _db.BlogCategories.Add(existing);
                    await _db.SaveChangesAsync();
                }
                cats[slug] = existing.Id;
            }

            var featured = true; // the newest post is featured; staff can change it in the admin
            foreach (var p in doc.RootElement.GetProperty("posts").EnumerateArray())
            {
                var html = S(p, "html_en");
                var published = DateTimeOffset.TryParse(S(p, "created_at"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt) ? dt.ToUnixTimeMilliseconds() : (long?)null;
                _db.BlogPosts.Add(new BlogPost
                {
                    CreatedBy = by, TitleEn = S(p, "title_en"), TitleBn = S(p, "title_bn") is { Length: > 0 } tb ? tb : null, Slug = S(p, "slug"),
                    ContentEn = html, ContentBn = S(p, "html_bn") is { Length: > 0 } cb ? cb : null,
                    CategoryId = cats.TryGetValue(S(p, "category_slug"), out var cid) ? cid : cats.Values.First(),
                    AuthorName = "Property Index", ImageUrl = S(p, "image") is { Length: > 0 } img ? img : null,
                    MetaDescription = S(p, "meta_description") is { Length: > 0 } md ? md : null,
                    PublishedAt = published, Featured = featured, Status = true,
                });
                featured = false;
            }
            await _db.SaveChangesAsync();
        }
    }
}
