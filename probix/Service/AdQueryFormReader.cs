using System.Text.Json;
using System.Text.RegularExpressions;

namespace ProBix.Service
{
    /// Reads what a lead-form submission says outright (English or Bangla). It never guesses the lead's type: purpose,
    /// property type and area come from the campaign settings SEO chooses.
    public static class AdQueryFormReader
    {
        // \b does not work next to Bangla letters, so Bangla words are matched as plain substrings.
        private static readonly Regex RentWords = new(@"\b(rent|rental|rented)\b|ভাড়া", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex BachelorWords = new(@"\bbachelor\b|ব্যাচেলর|ব্যাচেলার|ব্যাচেলোর", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex FamilyWords = new(@"\bfamily\b|ফ্যামিলি|পরিবার", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// Family or bachelor, when a rent form asks. true = bachelor, false = family, null = not asked.
        public static bool? ReadBachelor(string? formAnswersJson)
        {
            if (string.IsNullOrWhiteSpace(formAnswersJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(formAnswersJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
                foreach (var p in doc.RootElement.EnumerateObject())
                {
                    var question = Clean(p.Name);
                    if (!(RentWords.IsMatch(question) || BachelorWords.IsMatch(question) || FamilyWords.IsMatch(question))) continue;
                    var answer = Clean(p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString());
                    if (BachelorWords.IsMatch(answer)) return true;
                    if (FamilyWords.IsMatch(answer)) return false;
                }
            }
            catch (JsonException) { }
            return null;
        }

        private static string Clean(string? s) => (s ?? string.Empty).Replace('_', ' ').Replace('-', ' ').Trim();
    }
}
