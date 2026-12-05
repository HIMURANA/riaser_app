using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Recruitment;
using System.Net.Mail;

namespace ProBix.Service.Recruitment
{
    public class IntakeRequest
    {
        public int? JobCircularId { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? CoverLetter { get; set; }
        public ECandidateSource Source { get; set; }
        public string? SourceMessageId { get; set; }
        public byte[]? CvBytes { get; set; }
        public string? CvFileName { get; set; }
    }

    public record IntakeResult(bool Created, Candidate? Candidate, string? Message, int? DuplicateOfId = null);

    /// The single path every automated source (website form, email intake) goes through to become a
    /// candidate: store the CV privately, read it with AI, fill gaps, reject duplicates, save.
    public interface ICandidateIntakeService
    {
        Task<IntakeResult> IngestAsync(IntakeRequest request);
        Task<Candidate?> FindDuplicateAsync(int? jobCircularId, string? email, string? phone, int? excludeId = null);
    }

    public class CandidateIntakeService : ICandidateIntakeService
    {
        private readonly AppDbContext _db;
        private readonly ICvStorageService _storage;
        private readonly ICvParserService _parser;
        private readonly ILogger<CandidateIntakeService> _logger;

        public CandidateIntakeService(AppDbContext db, ICvStorageService storage, ICvParserService parser, ILogger<CandidateIntakeService> logger)
        {
            _db = db;
            _storage = storage;
            _parser = parser;
            _logger = logger;
        }

        public static string? NormalizeEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;
            var e = email.Trim().ToLowerInvariant();
            if (e.Length > 255) return null;
            try
            {
                return new MailAddress(e).Address == e ? e : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public static string? PhoneKey(string? phone)
        {
            var key = PhoneNumberHelper.ToBangladeshiMsisdn(phone);
            return key is { Length: >= 7 and <= 20 } ? key : null;
        }

        /// Fills only the fields HR/the applicant left empty — never overwrites what a person typed.
        public static void FillEmpty(Candidate c, CvExtraction x)
        {
            c.Name = string.IsNullOrWhiteSpace(c.Name) ? x.Name ?? c.Name : c.Name;
            if (string.IsNullOrWhiteSpace(c.Email)) c.Email = NormalizeEmail(x.Email);
            if (string.IsNullOrWhiteSpace(c.Phone) && x.Phone != null)
            {
                c.Phone = x.Phone;
                c.PhoneKey = PhoneKey(x.Phone);
            }
            c.CurrentCompany ??= x.CurrentCompany;
            c.CurrentPosition ??= x.CurrentPosition;
            c.ExperienceYears ??= x.ExperienceYears;
            c.CurrentSalary ??= x.CurrentSalary;
            c.ExpectedSalary ??= x.ExpectedSalary;
            c.Education ??= x.Education;
            c.Skills ??= x.Skills;
            c.Address ??= x.Address;
            c.Summary ??= x.Summary;
        }

        /// Same circular + same email or same phone = the same applicant. (Applying to a different circular is fine.)
        public async Task<Candidate?> FindDuplicateAsync(int? jobCircularId, string? email, string? phone, int? excludeId = null)
        {
            var e = NormalizeEmail(email);
            var p = PhoneKey(phone);
            if (e == null && p == null) return null;

            return await _db.Candidates.AsNoTracking()
                .Where(c => c.JobCircularId == jobCircularId && (excludeId == null || c.Id != excludeId))
                .Where(c => (e != null && c.Email == e) || (p != null && c.PhoneKey == p))
                .FirstOrDefaultAsync();
        }

        public async Task<IntakeResult> IngestAsync(IntakeRequest r)
        {
            if (!string.IsNullOrEmpty(r.SourceMessageId))
            {
                var seen = await _db.Candidates.AsNoTracking().Where(c => c.SourceMessageId == r.SourceMessageId).Select(c => c.Id).FirstOrDefaultAsync();
                if (seen != 0) return new IntakeResult(false, null, "This email was already imported.", seen);
            }

            var candidate = new Candidate
            {
                JobCircularId = r.JobCircularId,
                Name = (r.Name ?? "").Trim(),
                Email = NormalizeEmail(r.Email),
                Phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim(),
                CoverLetter = string.IsNullOrWhiteSpace(r.CoverLetter) ? null : r.CoverLetter.Trim(),
                Source = r.Source,
                SourceMessageId = r.SourceMessageId,
                Status = ECandidateStatus.Applied
            };
            candidate.PhoneKey = PhoneKey(candidate.Phone);

            StoredCv? cv = null;
            if (r.CvBytes is { Length: > 0 })
            {
                var (saved, error) = await _storage.SaveAsync(r.CvBytes, r.CvFileName ?? "cv.pdf");
                if (saved == null) return new IntakeResult(false, null, error);
                cv = saved;
                candidate.CvFile = cv.FileName;
                candidate.CvOriginalName = cv.OriginalName;

                if (_parser.IsConfigured)
                {
                    var (data, parseError) = await _parser.ExtractAsync(r.CvBytes, cv.Extension);
                    if (data != null)
                    {
                        FillEmpty(candidate, data);
                        candidate.AiStatus = EAiParseStatus.Parsed;
                    }
                    else
                    {
                        _logger.LogInformation("CV not parsed for new candidate: {Reason}", parseError);
                        candidate.AiStatus = EAiParseStatus.Failed;
                    }
                }
            }

            // Last-resort name so a parse failure never drops a real application.
            if (string.IsNullOrWhiteSpace(candidate.Name) && candidate.Email != null)
                candidate.Name = candidate.Email.Split('@')[0];

            if (string.IsNullOrWhiteSpace(candidate.Name))
            {
                _storage.Delete(candidate.CvFile);
                return new IntakeResult(false, null, "Name is required.");
            }
            if (candidate.Email == null && candidate.PhoneKey == null)
            {
                _storage.Delete(candidate.CvFile);
                return new IntakeResult(false, null, "A valid email or phone number is required.");
            }

            var duplicate = await FindDuplicateAsync(candidate.JobCircularId, candidate.Email, candidate.Phone);
            if (duplicate != null)
            {
                _storage.Delete(candidate.CvFile);
                return new IntakeResult(false, null, "This applicant has already applied for this position.", duplicate.Id);
            }

            _db.Candidates.Add(candidate);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                // Most likely two deliveries of the same email racing on the unique Message-ID index.
                _logger.LogWarning(ex, "Candidate save failed");
                _storage.Delete(candidate.CvFile);
                return new IntakeResult(false, null, "Could not save the application. Please try again.");
            }

            return new IntakeResult(true, candidate, null);
        }
    }
}
