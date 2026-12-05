using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Recruitment;
using System.Text.RegularExpressions;

namespace ProBix.Service.Recruitment
{
    public class EmailApplicationInput
    {
        public string? MessageId { get; set; }
        public string? FromEmail { get; set; }
        public string? FromName { get; set; }
        public string? To { get; set; }
        public string? Subject { get; set; }
        public string? Text { get; set; }
        public List<(string FileName, byte[] Bytes)> Attachments { get; set; } = new();
    }

    public record EmailApplicationResult(EEmailIntakeOutcome Outcome, int? CandidateId, string? Message, bool MatchedCircular = false);

    /// Turns an application email into a candidate. Used by every email source (IMAP mailbox poller and the
    /// webhook endpoint) so they behave identically.
    public interface IEmailApplicationService
    {
        Task<int?> MatchCircularAsync(EmailApplicationInput input, bool subjectAndRecipientOnly = false);

        /// True when the mail carries something that can be a CV.
        bool HasCv(EmailApplicationInput input);

        /// Mailbox mode: ignore mail that is clearly not a new application.
        Task<string?> SkipReasonAsync(EmailApplicationInput input, int? circularId);

        Task<EmailApplicationResult> ProcessAsync(EmailApplicationInput input);
    }

    public class EmailApplicationService : IEmailApplicationService
    {
        public static readonly Regex CircularCode = new(@"JC-\d{4}-\d{3,}", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        public static readonly string[] CvExtensions = { ".pdf", ".docx", ".png", ".jpg", ".jpeg" };
        private static readonly Regex AutomatedSender = new(@"(no-?reply|do-?not-?reply|mailer-daemon|postmaster|bounce|notification)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ReplyPrefix = new(@"^\s*(re|fwd?|aw)\s*:", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly AppDbContext _db;
        private readonly ICandidateIntakeService _intake;

        public EmailApplicationService(AppDbContext db, ICandidateIntakeService intake)
        {
            _db = db;
            _intake = intake;
        }

        public async Task<int?> MatchCircularAsync(EmailApplicationInput input, bool subjectAndRecipientOnly = false)
        {
            // Match by the code the candidate was asked to quote: subject first, then recipient (plus-address), then body.
            // The mailbox reader passes subjectAndRecipientOnly so a code mentioned in passing in the body isn't enough.
            var haystacks = subjectAndRecipientOnly ? new[] { input.Subject, input.To } : new[] { input.Subject, input.To, input.Text };
            foreach (var haystack in haystacks)
            {
                var m = haystack == null ? null : CircularCode.Match(haystack);
                if (m is not { Success: true }) continue;

                var code = m.Value.ToUpperInvariant();
                var id = await _db.JobCirculars.Where(j => j.Code == code).Select(j => (int?)j.Id).FirstOrDefaultAsync();
                if (id != null) return id;
            }
            return null;
        }

        /// Prefers a PDF, then DOCX, over images (email signatures are often PNG/JPG logos), largest first.
        private static (string FileName, byte[] Bytes)? PickCv(EmailApplicationInput input) =>
            input.Attachments
                .Where(a => CvExtensions.Contains(Path.GetExtension(a.FileName ?? "").ToLowerInvariant()) && a.Bytes.Length is > 0 and <= (int)CvStorageService.MaxBytes)
                .OrderBy(a => Path.GetExtension(a.FileName).ToLowerInvariant() switch { ".pdf" => 0, ".docx" => 1, _ => 2 })
                .ThenByDescending(a => a.Bytes.Length)
                .Select(a => ((string, byte[])?)a)
                .FirstOrDefault();

        public bool HasCv(EmailApplicationInput input) => PickCv(input) != null;

        public async Task<string?> SkipReasonAsync(EmailApplicationInput input, int? circularId)
        {
            if (string.IsNullOrWhiteSpace(input.FromEmail)) return "no sender address";
            if (AutomatedSender.IsMatch(input.FromEmail)) return "automated sender";

            // Mailbox mode only imports mail that quotes the code of a job circular that exists.
            if (circularId == null) return "no matching job circular";

            // A reply from someone already in the candidate list that keeps the code in the subject (for example a
            // candidate returning a signed letter) is not a new application.
            if (input.Subject != null && ReplyPrefix.IsMatch(input.Subject))
            {
                var email = CandidateIntakeService.NormalizeEmail(input.FromEmail);
                if (email != null && await _db.Candidates.AnyAsync(c => c.Email == email)) return "reply from an existing candidate";
            }

            return null;
        }

        public async Task<EmailApplicationResult> ProcessAsync(EmailApplicationInput input)
        {
            var circularId = await MatchCircularAsync(input);
            var cv = PickCv(input);
            var text = input.Text;

            var result = await _intake.IngestAsync(new IntakeRequest
            {
                JobCircularId = circularId,
                Name = input.FromName,
                Email = input.FromEmail,
                CoverLetter = text is { Length: > 5000 } ? text[..5000] : text,
                Source = ECandidateSource.Email,
                SourceMessageId = string.IsNullOrWhiteSpace(input.MessageId) ? null : input.MessageId.Trim(),
                CvBytes = cv?.Bytes,
                CvFileName = cv?.FileName
            });

            if (result.Created) return new EmailApplicationResult(EEmailIntakeOutcome.Imported, result.Candidate!.Id, null, circularId != null);
            if (result.DuplicateOfId != null) return new EmailApplicationResult(EEmailIntakeOutcome.Duplicate, result.DuplicateOfId, result.Message, circularId != null);
            return new EmailApplicationResult(EEmailIntakeOutcome.Failed, null, result.Message, circularId != null);
        }
    }
}
