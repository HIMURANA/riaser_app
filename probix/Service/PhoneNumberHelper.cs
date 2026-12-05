using System.Linq;
using ProBix.Entity.Lead;

namespace ProBix.Service
{
    /// <summary>
    /// Client phones are stored in mixed formats ("01618128108", "+880 1618-128108", "8801618128108", ...), so exact
    /// string matching misses the same number. These filters compare the last 10 digits instead (see
    /// <see cref="PhoneNumberHelper.ToSearchKey"/>); they translate to SQL (REPLACE + LIKE).
    /// </summary>
    public static class ClientPhoneQueryExtensions
    {
        public static IQueryable<ClientInformation> WhereSamePhone(this IQueryable<ClientInformation> query, string? phone)
        {
            var key = PhoneNumberHelper.ToSearchKey(phone);
            if (key == null) return query.Where(_ => false);

            // Shorter than a full subscriber number: only an exact digit match counts, so "1234" can't match every number ending in it.
            return key.Length < 10
                ? query.Where(c => c.Phone != null && c.Phone.Replace(" ", "").Replace("-", "").Replace("+", "").Replace("(", "").Replace(")", "") == key)
                : query.Where(c => c.Phone != null && c.Phone.Replace(" ", "").Replace("-", "").Replace("+", "").Replace("(", "").Replace(")", "").EndsWith(key));
        }
    }

    /// <summary>
    /// Numbers are entered/stored in local Bangladeshi format (e.g. "01709xxxxxx") across
    /// the app, but the WhatsApp Cloud API needs a full MSISDN with country code
    /// (e.g. "8801709xxxxxx", as in Meta's own examples). Centralize that conversion here
    /// so every WhatsApp call site formats numbers the same way.
    /// </summary>
    public static class PhoneNumberHelper
    {
        public static string? ToBangladeshiMsisdn(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return null;

            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return null;

            if (digits.StartsWith("880")) return digits;
            if (digits.StartsWith("0")) return "880" + digits[1..];
            if (digits.Length == 10) return "880" + digits;

            return digits;
        }

        /// The local "01XXXXXXXXX" form the app stores, from any of "+8801…", "8801…", "01…" or "1…".
        /// Non-Bangladeshi numbers come back as plain digits.
        public static string? ToBangladeshiLocal(string? phone)
        {
            var msisdn = ToBangladeshiMsisdn(phone);
            if (msisdn == null) return null;
            return msisdn.StartsWith("880") ? "0" + msisdn[3..] : msisdn;
        }

        /// <summary>
        /// Returns the last 10 significant digits of a phone string (after stripping spaces,
        /// dashes, parentheses and any leading country-code prefix 880/88/0).
        /// Use this to compare phone numbers regardless of how they were entered.
        /// Returns null for empty or non-numeric input.
        /// </summary>
        public static string? ToSearchKey(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return null;
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return null;
            // Keep last 10 digits — Bangladeshi subscriber numbers are always 10 digits after the 0/880.
            return digits.Length > 10 ? digits[^10..] : digits;
        }

        /// <summary>
        /// The digits a list search looks for inside a stored phone once its formatting is removed
        /// (<c>Phone.Replace(" ","").Replace("-","")...Contains(key)</c>). A full number gives its last 10 digits; a partial
        /// one loses its "880" / "0" prefix, so "01675827778", "+880 1675-827778" and "8801675827778" all give "1675827778",
        /// and "01675" gives "1675". That matches both "01675827778" and "+880 1675-827778" as stored.
        /// Returns null when the term has fewer than 3 digits (not a phone search). Same rule as phoneSearchKey() in the app.
        /// </summary>
        public static string? ToContainsKey(string? term)
        {
            if (string.IsNullOrWhiteSpace(term)) return null;
            var digits = new string(term.Where(char.IsDigit).ToArray());
            if (digits.Length > 10) digits = digits[^10..];
            else if (digits.StartsWith("880")) digits = digits[3..];
            else if (digits.StartsWith("0")) digits = digits[1..];
            return digits.Length >= 3 ? digits : null;
        }
    }
}
