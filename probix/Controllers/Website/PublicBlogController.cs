using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Service;

namespace ProBix.Controllers.Website
{
    public class PublicBlogCommentRequest
    {
        public string? Slug { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Comment { get; set; }
        /// Honeypot: real visitors never fill this (hidden field).
        public string? Website { get; set; }
    }

    /// Public read API for the blog (list with filters, one article with table of contents, related posts, approved comments)
    /// plus the comment form and a view counter. Article HTML written in the admin is sanitised here; comments are plain text
    /// and wait for staff approval. Only posts that are active and already published (scheduled posts stay hidden) are served.
    [ApiController]
    [AllowAnonymous]
    public class PublicBlogController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public PublicBlogController(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        private string? Media(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return path;
            var rel = path.TrimStart('/');
            var configured = _config["Media:PublicBaseUrl"];
            var local = System.IO.File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "uploads", rel.Replace('/', Path.DirectorySeparatorChar)));
            var origin = !local && !string.IsNullOrWhiteSpace(configured) ? configured.TrimEnd('/') : $"{Request.Scheme}://{Request.Host}";
            return $"{origin}/uploads/{rel}";
        }

        private static object? Pair(string? en, string? bn) => string.IsNullOrWhiteSpace(en) && string.IsNullOrWhiteSpace(bn) ? null : new { en = en ?? "", bn = string.IsNullOrWhiteSpace(bn) ? en ?? "" : bn };

        private static readonly Regex Tag = new("<[^>]+>", RegexOptions.Compiled);
        private static string PlainText(string? html) => string.IsNullOrWhiteSpace(html) ? "" : Regex.Replace(System.Net.WebUtility.HtmlDecode(Tag.Replace(html, " ")), @"\s+", " ").Trim();
        private static string Excerpt(string? explicitText, string? html)
        {
            if (!string.IsNullOrWhiteSpace(explicitText)) return explicitText.Trim();
            var text = PlainText(html);
            if (text.Length <= 180) return text;
            var cut = text[..180];
            var space = cut.LastIndexOf(' ');
            return (space > 100 ? cut[..space] : cut) + "…";
        }
        private static int Minutes(int? set, string? htmlEn, string? htmlBn)
        {
            if (set is > 0) return set.Value;
            var words = PlainText(string.IsNullOrWhiteSpace(htmlEn) ? htmlBn : htmlEn).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            return Math.Max(1, (int)Math.Ceiling(words / 200.0));
        }
        private static string[] TagList(string? tags) => (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        private static long Published(BlogPost p) => p.PublishedAt ?? p.CreatedAt;

        private async Task<(List<BlogPost> posts, Dictionary<int, BlogCategory> cats)> LoadAsync()
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var posts = await _db.BlogPosts.AsNoTracking().Where(p => p.Status && p.Slug != null && (p.PublishedAt == null || p.PublishedAt <= now)).ToListAsync();
            var cats = await _db.BlogCategories.AsNoTracking().Where(c => c.Status).ToDictionaryAsync(c => c.Id);
            // posts of a hidden category are hidden as well
            posts = posts.Where(p => cats.ContainsKey(p.CategoryId)).ToList();
            return (posts, cats);
        }

        private object Card(BlogPost p, Dictionary<int, BlogCategory> cats)
        {
            cats.TryGetValue(p.CategoryId, out var c);
            return new
            {
                slug = p.Slug,
                title = Pair(p.TitleEn, p.TitleBn),
                excerpt = Pair(Excerpt(p.ExcerptEn, p.ContentEn), Excerpt(p.ExcerptBn, p.ContentBn)),
                image = Media(p.ImageUrl),
                category = c == null ? null : new { slug = c.Slug, name = Pair(c.NameEn, c.NameBn) },
                author = p.AuthorName,
                published_at = Published(p),
                reading_minutes = Minutes(p.ReadingMinutes, p.ContentEn, p.ContentBn),
                tags = TagList(p.Tags),
                featured = p.Featured,
            };
        }

        // ------------------------------------------------------------------ list
        /// GET api/public/blog?category=&tag=&year=&q=&page=&page_size=
        [HttpGet("api/public/blog")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> List([FromQuery] string? category, [FromQuery] string? tag, [FromQuery] int? year, [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery(Name = "page_size")] int pageSize = 9)
        {
            var (all, cats) = await LoadAsync();
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 24);

            IEnumerable<BlogPost> f = all;
            if (!string.IsNullOrWhiteSpace(category)) { var slug = category.Trim().ToLowerInvariant(); f = f.Where(p => cats[p.CategoryId].Slug == slug); }
            if (!string.IsNullOrWhiteSpace(tag)) { var t = tag.Trim().ToLowerInvariant(); f = f.Where(p => TagList(p.Tags).Contains(t)); }
            if (year is > 1990 and < 2200) f = f.Where(p => DateTimeOffset.FromUnixTimeMilliseconds(Published(p)).Year == year);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                if (term.Length > 80) term = term[..80];
                f = f.Where(p => (p.TitleEn + " " + p.TitleBn + " " + p.ExcerptEn + " " + PlainText(p.ContentEn) + " " + p.Tags).Contains(term, StringComparison.OrdinalIgnoreCase));
            }
            var filtered = f.OrderByDescending(Published).ToList();

            var firstPage = page == 1 && string.IsNullOrWhiteSpace(category) && string.IsNullOrWhiteSpace(tag) && year == null && string.IsNullOrWhiteSpace(q);
            var featured = firstPage ? (filtered.FirstOrDefault(p => p.Featured) ?? filtered.FirstOrDefault()) : null;
            var rest = featured == null ? filtered : filtered.Where(p => p.Id != featured.Id).ToList();
            var items = rest.Skip((page - 1) * pageSize).Take(pageSize).Select(p => Card(p, cats)).ToList();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    featured = featured == null ? null : Card(featured, cats),
                    items,
                    total = filtered.Count,
                    page,
                    page_size = pageSize,
                    has_more = (page * pageSize) < rest.Count,
                    categories = cats.Values.OrderBy(c => c.SerialNo).Select(c => new { slug = c.Slug, name = Pair(c.NameEn, c.NameBn), count = all.Count(p => p.CategoryId == c.Id) }).Where(c => c.count > 0),
                    archives = all.GroupBy(p => DateTimeOffset.FromUnixTimeMilliseconds(Published(p)).Year).OrderByDescending(g => g.Key).Select(g => new { year = g.Key, count = g.Count() }),
                    tags = all.SelectMany(p => TagList(p.Tags)).GroupBy(t => t).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Take(20).Select(g => new { tag = g.Key, count = g.Count() }),
                }
            });
        }

        // ------------------------------------------------------------------ one article
        private static readonly Regex Heading = new(@"<(h[2-4])>(.*?)</\1>", RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase);

        /// Adds an id to every h2-h4 and returns the table of contents.
        private static (string html, List<object> toc) WithToc(string? cleanHtml)
        {
            var toc = new List<object>();
            if (string.IsNullOrEmpty(cleanHtml)) return ("", toc);
            var used = new HashSet<string>();
            var html = Heading.Replace(cleanHtml, m =>
            {
                var text = PlainText(m.Groups[2].Value);
                if (text.Length == 0) return m.Value;
                var id = Regex.Replace(text.ToLowerInvariant(), @"[^\p{L}\p{Nd}]+", "-").Trim('-');
                if (id.Length == 0) id = "section";
                var unique = id; var n = 2;
                while (!used.Add(unique)) unique = $"{id}-{n++}";
                toc.Add(new { id = unique, text, level = int.Parse(m.Groups[1].Value[1..]) });
                return $"<{m.Groups[1].Value} id=\"{unique}\">{m.Groups[2].Value}</{m.Groups[1].Value}>";
            });
            return (html, toc);
        }

        /// GET api/public/blog/{slug}
        [HttpGet("api/public/blog/{slug}")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Detail(string slug)
        {
            slug = (slug ?? "").Trim().ToLowerInvariant();
            var (all, cats) = await LoadAsync();
            var p = all.FirstOrDefault(x => x.Slug == slug);
            if (p == null) return NotFound(new { success = false, message = "Article not found." });

            var comments = await _db.BlogComments.AsNoTracking().Where(c => c.BlogId == p.Id && c.Status).OrderByDescending(c => c.Id).Take(50)
                .Select(c => new { c.Name, c.Comment, c.CreatedAt }).ToListAsync();

            var mine = TagList(p.Tags);
            var related = all.Where(x => x.Id != p.Id)
                .OrderByDescending(x => (x.CategoryId == p.CategoryId ? 2 : 0) + TagList(x.Tags).Intersect(mine).Count())
                .ThenByDescending(Published).Take(3).Select(x => Card(x, cats)).ToList();

            var (htmlEn, tocEn) = WithToc(HtmlText.Clean(p.ContentEn));
            var (htmlBn, tocBn) = WithToc(HtmlText.Clean(p.ContentBn));
            var card = Card(p, cats);

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    post = card,
                    html = Pair(htmlEn, htmlBn),
                    toc = new { en = tocEn, bn = tocBn.Count > 0 ? tocBn : tocEn },
                    meta_description = p.MetaDescription,
                    seo_title = p.SeoTitle,
                    views = p.Views,
                    comments = comments.Select(c => new { name = c.Name, text = c.Comment, at = c.CreatedAt }),
                    related,
                    categories = cats.Values.OrderBy(c => c.SerialNo).Select(c => new { slug = c.Slug, name = Pair(c.NameEn, c.NameBn), count = all.Count(x => x.CategoryId == c.Id) }).Where(c => c.count > 0),
                }
            });
        }

        /// POST api/public/blog/{slug}/view — counts one reading (the page calls it once per browser session).
        [HttpPost("api/public/blog/{slug}/view")]
        [EnableRateLimiting("public-submit")]
        public async Task<IActionResult> View(string slug)
        {
            slug = (slug ?? "").Trim().ToLowerInvariant();
            await _db.BlogPosts.Where(p => p.Slug == slug && p.Status).ExecuteUpdateAsync(s => s.SetProperty(p => p.Views, p => p.Views + 1)); // atomic: no read-modify-write race
            return Ok(new { success = true });
        }

        // ------------------------------------------------------------------ comments
        /// POST api/public/blog/comments — plain text, saved unapproved; staff approve it in Website management > Blog comments.
        [HttpPost("api/public/blog/comments")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(8 * 1024)]
        public async Task<IActionResult> Comment([FromBody] PublicBlogCommentRequest r)
        {
            if (!string.IsNullOrWhiteSpace(r.Website)) return Ok(new { success = true, pending = true }); // bots fill the hidden field

            var name = PlainText(r.Name);
            var text = PlainText(r.Comment);
            var email = (r.Email ?? "").Trim();
            if (name.Length < 2 || name.Length > 80) return BadRequest(new { success = false, field = "name", message = "Please enter your name." });
            if (text.Length < 5 || text.Length > 1000) return BadRequest(new { success = false, field = "comment", message = "Please write a comment of 5 to 1000 characters." });
            if (email.Length > 0 && (email.Length > 200 || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))) return BadRequest(new { success = false, field = "email", message = "Please check the email address." });

            var slug = (r.Slug ?? "").Trim().ToLowerInvariant();
            var postId = await _db.BlogPosts.AsNoTracking().Where(p => p.Slug == slug && p.Status).Select(p => (int?)p.Id).FirstOrDefaultAsync();
            if (postId == null) return NotFound(new { success = false, message = "Article not found." });

            var since = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            if (await _db.BlogComments.AsNoTracking().AnyAsync(c => c.BlogId == postId && c.Name == name && c.Comment == text && c.CreatedAt >= since)) return Ok(new { success = true, pending = true });

            _db.BlogComments.Add(new BlogComment { BlogId = postId.Value, Name = name, Email = email.Length == 0 ? null : email, Comment = text, Status = false });
            await _db.SaveChangesAsync();
            return Ok(new { success = true, pending = true });
        }
    }
}
