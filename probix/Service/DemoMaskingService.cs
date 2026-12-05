using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProBix.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ProBix.Service
{
    /// Masks personal / company information in API responses served to read-only demo sessions.
    /// Strategy (defence in depth, applied to every JSON string/property):
    ///   1. Value based   - every real user's name / phone / email / employee id is swapped for a
    ///                      stable pseudonym (same person => same fake identity everywhere on screen).
    ///   2. Pattern based - any BD mobile number or e-mail address is replaced even if it is not a user.
    ///   3. Key based     - photos, logos, attachments, addresses, IPs, GPS, secrets etc. are removed.
    ///   4. Company terms - configured company names are replaced (Demo:Mask:CompanyTerms).
    public class DemoMaskingService
    {
        private const string CacheKey = "demo-mask-map";

        private static readonly string[] FirstNames =
        {
            "Aarav","Nabila","Tanvir","Farhana","Imran","Sadia","Rafiq","Mitu","Kamal","Lamia","Sohel","Tasnim","Arif","Nusrat","Jahid",
            "Rima","Shuvo","Maliha","Fahim","Sharmin","Rakib","Anika","Zubair","Sumaiya","Habib","Tania","Nayeem","Priya","Masud","Ishrat",
            "Sabbir","Munia","Redwan","Joya","Asif","Ritu","Shakil","Bithi","Omar","Lipi","Rubel","Samia","Tareq","Nipa","Mahin","Dola",
            "Fardin","Sultana","Hasan","Moushumi"
        };

        private static readonly string[] LastNames =
        {
            "Rahman","Ahmed","Hossain","Khan","Chowdhury","Islam","Uddin","Sarkar","Akter","Mia","Karim","Sheikh","Biswas","Das","Roy",
            "Talukder","Mondal","Haque","Siddique","Majumder","Bhuiyan","Sikder","Miah","Alam","Parvez"
        };

        private static readonly string[] Reasons =
        {
            "Family function","Medical appointment","Personal work","Travel to hometown","School event","Short rest",
            "Bank work","Heavy traffic delay","Visiting a relative"
        };

        // Keep Bangla (and other non-ASCII) text readable instead of \uXXXX escapes.
        private static readonly JsonSerializerOptions WriteOptions = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        private const string Placeholder = "Demo notice: the original text is hidden in the demo environment.";

        // Image/file style keys -> null (UI falls back to initials / no image).
        private static readonly Regex NullKeys = new(
            @"(img|image|photo|avatar|picture|logo|attachment|signature|nid|passport|document|fileurl|filepath|filename|cv_file|cv_original)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Sensitive keys -> blanked.
        private static readonly Regex BlankKeys = new(
            @"^(password|address|presentaddress|permanentaddress|clockinip|clockoutip|ipaddress|ip|dob|birthdate|latitude|longitude|clockinlatitude|clockinlongitude|clockoutlatitude|clockoutlongitude|clockinlocation|clockoutlocation|officeaddress|roadno|roadnumber|houseno|housenumber|flatno|maplink|location|deviceid|devicename|secret|accesstoken|refreshtoken|nationalid|fathername|mothername)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ReasonKeys = new(
            @"^(reason|remarks?|notes?|comments?|rejectreason|rejectionreason|adminnote|cancelreason)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NoticeTextKeys = new(
            @"^(title|body|content|message|description|summary|subject)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Person names that belong to leads / sellers rather than staff (only masked when Demo:Product = crm).
        private static readonly Regex ClientNameKeys = new(
            @"^(fullName|clientName|customerName|affiliateName|referrerName|sellerName|ownerName|contactPerson|leadName|candidateName)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Any BD mobile number: optional +88 / +880 / 88 prefix, optional separators (spaces, dashes) between the digits.
        private static readonly Regex PhonePattern = new(@"(?<!\d)(?:(?:\+?88[\s-]?)?0|\+?88[\s-]?)[\s-]?1[3-9](?:[\s-]?\d){8}(?!\d)", RegexOptions.Compiled);
        private static readonly Regex EmailPattern = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IMemoryCache _cache;
        private readonly string[] _companyTerms;
        private readonly string _companyReplacement;
        private readonly bool _crm;

        public DemoMaskingService(IServiceScopeFactory scopeFactory, IMemoryCache cache, IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _cache = cache;
            _companyTerms = configuration.GetSection("Demo:Mask:CompanyTerms").Get<string[]>() ?? Array.Empty<string>();
            _companyReplacement = configuration["Demo:Mask:CompanyReplacement"] ?? "Acme Realty";
            _crm = string.Equals(configuration["Demo:Product"], "crm", StringComparison.OrdinalIgnoreCase);
        }

        private sealed class MaskMap
        {
            public Dictionary<string, string> Exact { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, string> NameLookup { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Regex? Names { get; set; }
        }

        public static string FakeName(int seed)
        {
            var h = Math.Abs((long)seed * 2654435761L);
            var first = FirstNames[(int)(h % FirstNames.Length)];
            var last = LastNames[(int)((h / FirstNames.Length + seed) % LastNames.Length)];
            return $"{first} {last}";
        }

        private static string FakePhone(int seed) => $"0170000{Math.Abs(seed) % 10000:D4}";
        private static string FakeEmail(int seed) => $"employee{Math.Abs(seed)}@demo-company.example";

        private static int Hash(string s)
        {
            var b = SHA256.HashData(Encoding.UTF8.GetBytes(s));
            return BitConverter.ToInt32(b, 0) & 0x7fffffff;
        }

        private async Task<MaskMap> GetMapAsync()
        {
            if (_cache.TryGetValue(CacheKey, out MaskMap? cached) && cached != null) return cached;

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var users = await db.Users.AsNoTracking()
                .Select(u => new { u.Id, u.Name, u.Phone, u.AlternativePhone, u.Email, u.EmployeeId })
                .ToListAsync();

            var map = new MaskMap();
            var names = new List<string>();
            foreach (var u in users)
            {
                var fake = FakeName(u.Id);
                if (!string.IsNullOrWhiteSpace(u.Name) && u.Name.Trim().Length >= 3)
                {
                    var n = u.Name.Trim();
                    if (map.NameLookup.TryAdd(n, fake)) names.Add(n);
                }
                if (!string.IsNullOrWhiteSpace(u.Phone)) map.Exact[u.Phone.Trim()] = FakePhone(u.Id);
                if (!string.IsNullOrWhiteSpace(u.AlternativePhone)) map.Exact[u.AlternativePhone.Trim()] = FakePhone(u.Id + 7);
                if (!string.IsNullOrWhiteSpace(u.Email)) map.Exact[u.Email.Trim()] = FakeEmail(u.Id);
                if (!string.IsNullOrWhiteSpace(u.EmployeeId)) map.Exact[u.EmployeeId.Trim()] = $"EMP-{u.Id:D4}";
            }

            // Job candidates are not users, so their identities are pseudonymised the same way (ids offset to avoid clashing with users).
            var candidates = await db.Candidates.AsNoTracking().Select(c => new { c.Id, c.Name, c.Phone, c.Email }).ToListAsync();
            foreach (var c in candidates)
            {
                var seed = 100000 + c.Id;
                if (!string.IsNullOrWhiteSpace(c.Name) && c.Name.Trim().Length >= 3)
                {
                    var n = c.Name.Trim();
                    if (map.NameLookup.TryAdd(n, FakeName(seed))) names.Add(n);
                }
                if (!string.IsNullOrWhiteSpace(c.Phone)) map.Exact.TryAdd(c.Phone.Trim(), FakePhone(seed));
                if (!string.IsNullOrWhiteSpace(c.Email)) map.Exact.TryAdd(c.Email.Trim(), FakeEmail(seed));
            }

            if (names.Count > 0)
            {
                var alt = string.Join("|", names.OrderByDescending(n => n.Length).Select(Regex.Escape));
                map.Names = new Regex($@"(?<![\p{{L}}\p{{N}}])(?:{alt})(?![\p{{L}}\p{{N}}])",
                    RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            }

            _cache.Set(CacheKey, map, TimeSpan.FromMinutes(10));
            return map;
        }

        public async Task<string> MaskJsonAsync(string json, string path)
        {
            JsonNode? root;
            try { root = JsonNode.Parse(json); }
            catch { return json; }
            if (root == null) return json;

            var map = await GetMapAsync();
            var isNotice = path.Contains("/notice", StringComparison.OrdinalIgnoreCase);
            var result = Walk(root, map, new MaskCtx(isNotice, path.Contains("/property-submissions", StringComparison.OrdinalIgnoreCase) || path.Contains("/property-inquiries", StringComparison.OrdinalIgnoreCase)));
            return result?.ToJsonString(WriteOptions) ?? "null";
        }

        private readonly record struct MaskCtx(bool IsNotice, bool NameIsPerson);

        private JsonNode? Walk(JsonNode? node, MaskMap map, MaskCtx ctx)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var kv in obj.ToList())
                    {
                        var k = kv.Key;
                        var child = kv.Value;
                        if (child is JsonValue val)
                        {
                            if (val.TryGetValue<string>(out var str))
                                obj[k] = MaskProperty(k, str, map, ctx);
                            else if (NullKeys.IsMatch(k) || BlankKeys.IsMatch(k))
                                obj[k] = null;
                        }
                        else if (child is JsonArray or JsonObject)
                        {
                            // Containers are mutated in place (re-assigning a node that already has a parent throws).
                            if (NullKeys.IsMatch(k) && child is JsonArray) obj[k] = new JsonArray();
                            else Walk(child, map, ctx);
                        }
                    }
                    return obj;

                case JsonArray arr:
                    for (var i = 0; i < arr.Count; i++)
                    {
                        if (arr[i] is JsonValue v && v.TryGetValue<string>(out var s)) arr[i] = MaskString(s, map);
                        else Walk(arr[i], map, ctx);
                    }
                    return arr;

                default:
                    return node;
            }
        }

        private JsonNode? MaskProperty(string key, string value, MaskMap map, MaskCtx ctx)
        {
            if (string.IsNullOrEmpty(value)) return value;
            if (NullKeys.IsMatch(key)) return null;
            if (BlankKeys.IsMatch(key)) return string.Equals(key, "password", StringComparison.OrdinalIgnoreCase) ? null : "-";
            if (ReasonKeys.IsMatch(key)) return Reasons[Hash(value) % Reasons.Length];
            if (ctx.IsNotice && NoticeTextKeys.IsMatch(key)) return Placeholder;

            // CRM demo: clients, sellers, referrers and affiliates are not users, so they are pseudonymised by key (same person => same fake name).
            if (_crm && (ClientNameKeys.IsMatch(key) || (ctx.NameIsPerson && key.Equals("name", StringComparison.OrdinalIgnoreCase))))
                return FakeName(Hash(value.Trim().ToLowerInvariant()));
            return MaskString(value, map);
        }

        private string MaskString(string value, MaskMap map)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;

            var trimmed = value.Trim();
            if (map.Exact.TryGetValue(trimmed, out var exact)) return exact;
            if (map.NameLookup.TryGetValue(trimmed, out var fullName)) return fullName;

            var s = value;

            if (map.Names != null)
            {
                try { s = map.Names.Replace(s, m => map.NameLookup.TryGetValue(m.Value, out var f) ? f : "Employee"); }
                catch (RegexMatchTimeoutException) { /* leave as is */ }
            }

            foreach (var term in _companyTerms)
            {
                if (!string.IsNullOrWhiteSpace(term) && s.Contains(term, StringComparison.OrdinalIgnoreCase))
                    s = Regex.Replace(s, Regex.Escape(term), _companyReplacement, RegexOptions.IgnoreCase);
            }

            s = PhonePattern.Replace(s, m => FakePhone(Hash(m.Value)));
            s = EmailPattern.Replace(s, m => FakeEmail(Hash(m.Value)));
            return s;
        }

        public void InvalidateCache() => _cache.Remove(CacheKey);
    }
}
