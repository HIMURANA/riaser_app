using System.Security.Cryptography;
using System.Text;

namespace ProBix.Service
{
    /// <summary>
    /// Builds/validates HMAC-signed, time-limited public links to the two documents WhatsApp
    /// needs to fetch anonymously (payslip and attendance-report PDFs) — Meta's Cloud API
    /// downloads document links server-side with no auth header, so those endpoints can't sit
    /// behind the normal JWT [Authorize]. Same signature scheme as WhatsAppWebhookController's
    /// X-Hub-Signature-256 check (HMACSHA256, fixed-time compare), just carried in the query
    /// string instead of a header, and with an expiry baked into what's signed.
    /// </summary>
    public interface ISignedLinkService
    {
        string BuildPayslipPdfLink(int payslipId, TimeSpan? validFor = null);
        bool ValidatePayslipToken(int payslipId, long exp, string? sig);

        string BuildAttendanceReportPdfLink(DateTime date, TimeSpan? validFor = null);
        bool ValidateAttendanceReportToken(string dateKey, long exp, string? sig);

        string BuildManagementReportPdfLink(string reportKey, TimeSpan? validFor = null);
        bool ValidateManagementReportToken(string reportKey, long exp, string? sig);

        string BuildLetterPdfLink(int letterId, TimeSpan? validFor = null);
        bool ValidateLetterToken(int letterId, long exp, string? sig);
    }

    public class SignedLinkService : ISignedLinkService
    {
        private readonly IConfiguration _configuration;

        public SignedLinkService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string Secret => _configuration["SignedLinks:Secret"] ?? "";
        private string BaseUrl => (_configuration["PublicApi:BaseUrl"] ?? "").TrimEnd('/');

        public string BuildPayslipPdfLink(int payslipId, TimeSpan? validFor = null)
        {
            var exp = DateTimeOffset.UtcNow.Add(validFor ?? TimeSpan.FromDays(7)).ToUnixTimeSeconds();
            var sig = Sign($"payslip:{payslipId}", exp);
            return $"{BaseUrl}/api/public/documents/payslip/{payslipId}/pdf?exp={exp}&sig={sig}";
        }

        public bool ValidatePayslipToken(int payslipId, long exp, string? sig) =>
            Validate($"payslip:{payslipId}", exp, sig);

        public string BuildAttendanceReportPdfLink(DateTime date, TimeSpan? validFor = null)
        {
            var dateKey = date.ToString("yyyy-MM-dd");
            var exp = DateTimeOffset.UtcNow.Add(validFor ?? TimeSpan.FromDays(2)).ToUnixTimeSeconds();
            var sig = Sign($"attendance-report:{dateKey}", exp);
            return $"{BaseUrl}/api/public/documents/attendance-report/{dateKey}/pdf?exp={exp}&sig={sig}";
        }

        public bool ValidateAttendanceReportToken(string dateKey, long exp, string? sig) =>
            Validate($"attendance-report:{dateKey}", exp, sig);

        public string BuildManagementReportPdfLink(string reportKey, TimeSpan? validFor = null)
        {
            var exp = DateTimeOffset.UtcNow.Add(validFor ?? TimeSpan.FromDays(3)).ToUnixTimeSeconds();
            var sig = Sign($"management-report:{reportKey}", exp);
            return $"{BaseUrl}/api/public/documents/management-report/{reportKey}/pdf?exp={exp}&sig={sig}";
        }

        public bool ValidateManagementReportToken(string reportKey, long exp, string? sig) =>
            Validate($"management-report:{reportKey}", exp, sig);

        // Offer / appointment letters: candidates open these from an email or WhatsApp link, so the
        // link stays valid longer than payslips (they may take days to review an offer).
        public string BuildLetterPdfLink(int letterId, TimeSpan? validFor = null)
        {
            var exp = DateTimeOffset.UtcNow.Add(validFor ?? TimeSpan.FromDays(30)).ToUnixTimeSeconds();
            var sig = Sign($"letter:{letterId}", exp);
            return $"{BaseUrl}/api/public/documents/letter/{letterId}/pdf?exp={exp}&sig={sig}";
        }

        public bool ValidateLetterToken(int letterId, long exp, string? sig) =>
            Validate($"letter:{letterId}", exp, sig);

        private bool Validate(string resourceKey, long exp, string? sig)
        {
            if (string.IsNullOrEmpty(sig)) return false;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > exp) return false;

            var expected = Sign(resourceKey, exp);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(sig));
        }

        private string Sign(string resourceKey, long exp)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(Secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{resourceKey}:{exp}"));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
