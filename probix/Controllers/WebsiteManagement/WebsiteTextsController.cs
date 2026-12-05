using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Admin API of "Website Texts": every sentence of the public website (the message files of pindex-web, listed in
    /// SeedFiles/message-catalog.json) with the staff's replacement, if any. The public read side is PublicSiteController.Texts.
    [ApiController]
    [Authorize]
    [Route("api/website-texts")]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class WebsiteTextsController : ControllerBase
    {
        /// The screen is opened from several menus (one per website group, each with its own key); any of them grants access.
        private static readonly string[] Keys = { "website_texts", "website_texts_properties", "website_texts_projects", "website_texts_guides", "website_texts_services", "website_texts_blog", "website_texts_company" };

        private static readonly Lazy<Dictionary<string, Dictionary<string, (string En, string Bn)>>> Catalog = new(LoadCatalog);
        private static readonly Regex Placeholder = new(@"\{\s*([A-Za-z_][A-Za-z0-9_]*)\s*[,}]", RegexOptions.Compiled);
        private static readonly Regex Tag = new(@"</?([A-Za-z][A-Za-z0-9]*)\s*/?>", RegexOptions.Compiled);

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public WebsiteTextsController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        private static Dictionary<string, Dictionary<string, (string En, string Bn)>> LoadCatalog()
        {
            var result = new Dictionary<string, Dictionary<string, (string En, string Bn)>>();
            foreach (var dir in new[] { Path.Combine(AppContext.BaseDirectory, "Data", "Seeders", "SeedFiles"), Path.Combine(Directory.GetCurrentDirectory(), "Data", "Seeders", "SeedFiles") })
            {
                var p = Path.Combine(dir, "message-catalog.json");
                if (!System.IO.File.Exists(p)) continue;
                using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(p));
                foreach (var ns in doc.RootElement.EnumerateObject())
                {
                    var map = new Dictionary<string, (string En, string Bn)>();
                    foreach (var k in ns.Value.EnumerateObject())
                        map[k.Name] = (k.Value.GetProperty("en").GetString() ?? "", k.Value.GetProperty("bn").GetString() ?? "");
                    result[ns.Name] = map;
                }
                break;
            }
            return result;
        }

        private async Task<bool> Allowed(EPermissionType type)
        {
            foreach (var key in Keys) if (await _permissions.HasAsync(User, key, type)) return true;
            return false;
        }

        /// GET api/website-texts?ns=Loan,Land — the built-in texts of those namespaces (all when omitted) and the staff's replacements.
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string? ns)
        {
            if (!await Allowed(EPermissionType.Read)) return StatusCode(403, new { success = false, message = "You don't have permission to view this." });
            var wanted = (ns ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
            var catalog = Catalog.Value.Where(kv => wanted.Count == 0 || wanted.Contains(kv.Key))
                .ToDictionary(kv => kv.Key, kv => kv.Value.ToDictionary(x => x.Key, x => new { en = x.Value.En, bn = x.Value.Bn }));
            var overrides = await _db.TextOverrides.AsNoTracking().Where(x => wanted.Count == 0 || wanted.Contains(x.Namespace))
                .Select(x => new { ns = x.Namespace, key = x.TextKey, en = x.ValueEn, bn = x.ValueBn }).ToListAsync();
            return Ok(new { success = true, data = new { catalog, overrides } });
        }

        public class SaveRequest
        {
            public string Namespace { get; set; } = "";
            public string Key { get; set; } = "";
            public string? En { get; set; }
            public string? Bn { get; set; }
        }

        /// PUT api/website-texts — sets (or, when both languages are empty, removes) the replacement of one text.
        [HttpPut]
        public async Task<IActionResult> Save([FromBody] SaveRequest r)
        {
            if (!await Allowed(EPermissionType.Write)) return StatusCode(403, new { success = false, message = "You don't have permission to do this." });
            if (!Catalog.Value.TryGetValue(r.Namespace ?? "", out var map) || !map.TryGetValue(r.Key ?? "", out var def))
                return Ok(new { success = false, message = "Unknown text." });

            var en = string.IsNullOrWhiteSpace(r.En) ? null : r.En.Trim();
            var bn = string.IsNullOrWhiteSpace(r.Bn) ? null : r.Bn.Trim();
            // a text may only keep or drop wording, never lose its {placeholders} or <tags>, or the page that fills them in would break
            if (en != null && Mismatch(def.En, en) is { } e1) return Ok(new { success = false, message = "English text: " + e1 });
            if (bn != null && Mismatch(def.Bn, bn) is { } e2) return Ok(new { success = false, message = "Bangla text: " + e2 });
            if ((en?.Length ?? 0) > 4000 || (bn?.Length ?? 0) > 4000) return Ok(new { success = false, message = "Text is too long." });

            var row = await _db.TextOverrides.FirstOrDefaultAsync(x => x.Namespace == r.Namespace && x.TextKey == r.Key);
            if (en == null && bn == null)
            {
                if (row != null) { _db.TextOverrides.Remove(row); await _db.SaveChangesAsync(); }
                return Ok(new { success = true });
            }
            if (row == null) { row = new TextOverride { Namespace = r.Namespace!, TextKey = r.Key! }; _db.TextOverrides.Add(row); }
            row.ValueEn = en;
            row.ValueBn = bn;
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }

        private static string? Mismatch(string original, string edited)
        {
            var a = Placeholder.Matches(original).Select(m => m.Groups[1].Value).ToHashSet();
            var b = Placeholder.Matches(edited).Select(m => m.Groups[1].Value).ToHashSet();
            if (!a.SetEquals(b)) return a.Count == 0 ? "this text has no {placeholders}, remove the braces." : "keep the placeholders " + string.Join(", ", a.Select(x => "{" + x + "}")) + " exactly as they are.";
            var ta = Tag.Matches(original).Select(m => m.Groups[1].Value).OrderBy(x => x).ToList();
            var tb = Tag.Matches(edited).Select(m => m.Groups[1].Value).OrderBy(x => x).ToList();
            return ta.SequenceEqual(tb) ? null : "keep the formatting tags (<b>, <link> ...) exactly as they are.";
        }

        /// Used by the public endpoint.
        public static bool KnownText(string ns, string key) => Catalog.Value.TryGetValue(ns, out var m) && m.ContainsKey(key);
    }
}
