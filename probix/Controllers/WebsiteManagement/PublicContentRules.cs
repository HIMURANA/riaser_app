using System.Text.Json;
using System.Text.RegularExpressions;
using ProBix.Service;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Save-time rules shared by the public-section and content-block editors. They reject values the public site cannot
    /// render safely (unknown link schemes, protocol-relative links, malformed JSON, icon names with symbols) and clean
    /// rich text the same way the public reader does. They never change content that is already stored.
    public static class PublicContentRules
    {
        public const int MinSerial = 1;
        public const int MaxSerial = 999;

        private static readonly Regex IconName = new(@"^[a-z0-9-]{1,60}$", RegexOptions.Compiled);

        /// Empty is allowed. A link may be a site path, an http(s) URL, tel: or mailto:. Protocol-relative (//host) and javascript: are refused.
        public static string? LinkError(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            var u = url.Trim();
            if (u.StartsWith("//")) return "A link cannot start with //.";
            if (u.StartsWith('/') || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || u.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) || u.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)) return null;
            return "A link must start with /, https://, tel: or mailto:.";
        }

        /// Images are uploaded site paths (/uploads/...) or full http(s) URLs.
        public static string? ImageError(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            var p = path.Trim();
            if (p.StartsWith("//")) return "An image path cannot start with //.";
            if (p.StartsWith('/') || p.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || p.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) return null;
            return "An image must be an uploaded file path (starting with /) or a full http(s) URL.";
        }

        public static string? IconError(string? icon)
        {
            if (string.IsNullOrWhiteSpace(icon)) return null;
            return IconName.IsMatch(icon.Trim()) ? null : "Icon name may only contain lowercase letters, digits and hyphens.";
        }

        public static string? JsonError(string? raw, string label)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            try { JsonDocument.Parse(raw); return null; }
            catch (JsonException) { return $"{label} must be valid JSON."; }
        }

        /// Trims a short text field and turns blank into null.
        public static string? Short(string? value, int maxLength)
        {
            var v = (value ?? "").Trim();
            if (v.Length == 0) return null;
            return v.Length > maxLength ? v[..maxLength] : v;
        }

        /// Rich text: same cleaning as the public reader (only article markup survives; empty paragraphs are removed).
        public static string? Rich(string? html) => HtmlText.Clean(html);

        public static int ClampSerial(int serial) => Math.Clamp(serial, MinSerial, MaxSerial);
    }
}
