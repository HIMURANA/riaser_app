using ProBix.Entity.Product;
using ProBix.Entity.Submission;
using System.Text.RegularExpressions;

namespace ProBix.Service.Submission
{
    /// Normalisation + sanitising for everything a public visitor can type. Backend validation is the source of truth;
    /// the website validates only to be friendly.
    public static class SubmissionText
    {
        private static readonly Regex Tags = new("<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex Control = new(@"[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F]", RegexOptions.Compiled);
        private static readonly Regex Spaces = new(@"[ \t]{2,}", RegexOptions.Compiled);
        private static readonly Regex Newlines = new(@"\n{3,}", RegexOptions.Compiled);
        private static readonly Regex BdLocal = new(@"^01[3-9]\d{8}$", RegexOptions.Compiled);
        private static readonly Regex Email = new(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$", RegexOptions.Compiled);

        public static string? Clean(string? input, int max, bool multiline = false)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            var s = Control.Replace(input.Replace("\r\n", "\n").Replace("\r", "\n"), "");
            s = Tags.Replace(s, " ").Replace("<", "").Replace(">", "");
            if (!multiline) s = s.Replace("\n", " ");
            s = Spaces.Replace(s, " ");
            s = Newlines.Replace(s, "\n\n").Trim();
            if (s.Length == 0) return null;
            return s.Length > max ? s[..max].TrimEnd() : s;
        }

        /// Accepts 01XXXXXXXXX, 8801XXXXXXXXX, +8801XXXXXXXXX (spaces/dashes ignored, Bangla digits converted).
        /// Returns the local 11-digit form, or null when it isn't a Bangladeshi mobile number.
        public static string? NormalizeBdPhone(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            var digits = new string(input.Select(c => c >= '০' && c <= '৯' ? (char)('0' + (c - '০')) : c).Where(char.IsDigit).ToArray());
            if (digits.StartsWith("880")) digits = "0" + digits[3..];
            else if (digits.Length == 10 && digits.StartsWith("1")) digits = "0" + digits;
            return BdLocal.IsMatch(digits) ? digits : null;
        }

        public static string? NormalizeEmail(string? input)
        {
            var e = input?.Trim().ToLowerInvariant();
            return !string.IsNullOrEmpty(e) && e.Length <= 255 && Email.IsMatch(e) ? e : null;
        }
    }

    /// Scores how much usable property information a submission carries and buckets it. Pure function, no I/O,
    /// so the inbox, the API and (later) tests all agree. Land submissions skip the building-only fields.
    public static class SubmissionClassifier
    {
        public static (int Score, ESubmissionLevel Level) Classify(PropertySubmission s, int imageCount)
        {
            var isLand = s.Purpose == PurposeType.Land;
            var items = new List<(int Weight, bool Has)>
            {
                (8, s.Purpose != null),
                (10, s.PropertyTypeId != null),
                (15, s.AreaId != null || !string.IsNullOrWhiteSpace(s.LocationText)),
                (5, !string.IsNullOrWhiteSpace(s.Address)),
                (12, s.Size is > 0),
                (10, s.Price is > 0),
                (5, s.OwnershipType != null),
                (5, !string.IsNullOrWhiteSpace(s.Description)),
                (4, !string.IsNullOrWhiteSpace(s.Amenities) && s.Amenities != "[]"),
                (5, imageCount > 0),
                (3, !string.IsNullOrWhiteSpace(s.Facing)),
            };
            if (!isLand)
            {
                items.AddRange(new[]
                {
                    (7, s.Bedrooms != null),
                    (5, s.Bathrooms != null),
                    (3, s.Balconies != null),
                    (3, !string.IsNullOrWhiteSpace(s.Floor)),
                    (5, s.Condition != null),
                });
            }

            var total = items.Sum(i => i.Weight);
            var earned = items.Where(i => i.Has).Sum(i => i.Weight);
            var score = (int)Math.Round(earned * 100.0 / total);

            if (earned == 0) return (0, ESubmissionLevel.ContactOnly);

            var essentials = s.Purpose != null && s.PropertyTypeId != null
                && (s.AreaId != null || !string.IsNullOrWhiteSpace(s.LocationText))
                && s.Size is > 0 && s.Price is > 0;

            var level = score switch
            {
                >= 85 when essentials => ESubmissionLevel.Complete,
                >= 60 => ESubmissionLevel.NearComplete,
                >= 30 => ESubmissionLevel.Partial,
                _ => ESubmissionLevel.MinimalInfo
            };
            return (score, level);
        }
    }
}
