using Ganss.Xss;

namespace ProBix.Service
{
    /// Admin-written rich text (guides, blog, about pages) is stored as typed and cleaned when it is sent to the public website:
    /// only plain article markup survives (headings, paragraphs, lists, bold / italic, links, images, tables); scripts, styles, classes and event handlers never do.
    public static class HtmlText
    {
        private static readonly HtmlSanitizer Sanitizer = Build();

        private static HtmlSanitizer Build()
        {
            var s = new HtmlSanitizer { KeepChildNodes = true }; // unwrap disallowed tags (span, div, font ...) but keep their text
            s.AllowedTags.Clear();
            foreach (var t in new[] { "p", "br", "h2", "h3", "h4", "ul", "ol", "li", "strong", "b", "em", "i", "a", "blockquote", "img", "table", "thead", "tbody", "tr", "th", "td", "hr" }) s.AllowedTags.Add(t);
            s.AllowedAttributes.Clear();
            foreach (var a in new[] { "href", "src", "alt", "title", "colspan", "rowspan" }) s.AllowedAttributes.Add(a);
            s.AllowedSchemes.Clear();
            foreach (var sc in new[] { "http", "https", "mailto", "tel" }) s.AllowedSchemes.Add(sc);
            s.PostProcessNode += (_, e) =>
            {
                if (e.Node is AngleSharp.Html.Dom.IHtmlAnchorElement a)
                {
                    a.SetAttribute("rel", "noopener noreferrer nofollow");
                    a.SetAttribute("target", "_blank");
                }
            };
            return s;
        }

        private static readonly System.Text.RegularExpressions.Regex EmptyBlocks = new(@"<(p|li|ol|ul|h[2-4]|strong|b|em|i)>(\s|&nbsp;|<br\s*/?>)*</\1>", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);
        private static readonly System.Text.RegularExpressions.Regex SplitLists = new(@"</(ol|ul)>\s*(?:<p>(?:\s|&nbsp;)*</p>\s*)*<\1>", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

        /// Sanitises admin HTML and tidies what copy-pasted editors leave behind: empty paragraphs / list items, and a list that was
        /// split into one list per item (which would restart the numbering at 1 every time).
        // Quill 2 (the admin editor) writes EVERY list as <ol> and marks bullet items with data-list="bullet" on the <li>.
        // Without this a bulleted list would turn into a numbered one on the website (the attribute is removed below).
        private static readonly System.Text.RegularExpressions.Regex QuillList = new(@"<ol>(.*?)</ol>", System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);
        private static readonly System.Text.RegularExpressions.Regex QuillItem = new(@"<li([^>]*)>(.*?)</li>", System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

        private static string FixQuillLists(string html) =>
            !html.Contains("data-list=", StringComparison.OrdinalIgnoreCase)
                ? html
                : QuillList.Replace(html, m =>
                {
                    var sb = new System.Text.StringBuilder();
                    string? open = null;
                    foreach (System.Text.RegularExpressions.Match li in QuillItem.Matches(m.Groups[1].Value))
                    {
                        var kind = li.Groups[1].Value.Contains("data-list=\"bullet\"", StringComparison.OrdinalIgnoreCase) ? "ul" : "ol";
                        if (kind != open)
                        {
                            if (open != null) sb.Append("</").Append(open).Append('>');
                            sb.Append('<').Append(kind).Append('>');
                            open = kind;
                        }
                        sb.Append("<li>").Append(li.Groups[2].Value).Append("</li>");
                    }
                    if (open != null) sb.Append("</").Append(open).Append('>');
                    return sb.Length == 0 ? m.Value : sb.ToString();
                });

        public static string? Clean(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return null;
            var clean = Sanitizer.Sanitize(FixQuillLists(html));
            string before;
            do { before = clean; clean = EmptyBlocks.Replace(clean, ""); } while (clean != before);
            do { before = clean; clean = SplitLists.Replace(clean, ""); } while (clean != before);
            return clean.Trim();
        }
    }
}
