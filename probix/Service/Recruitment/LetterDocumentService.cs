using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Recruitment;

namespace ProBix.Service.Recruitment
{
    public record LetterPdfResult(byte[] Bytes, string FileName, ELetterStatus Status);

    /// Renders a stored letter to PDF. Shared by the authenticated preview/download endpoint and the public
    /// signed-link endpoint (WhatsApp / email links) so the two can never drift apart.
    public class LetterDocumentService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly LetterPdfGenerator _pdf = new();

        public LetterDocumentService(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        public string CompanyName => _config["Recruitment:CompanyName"] is { Length: > 0 } n ? n : "";
        public string? CompanyAddress => _config["Recruitment:CompanyAddress"] is { Length: > 0 } a ? a : null;

        public async Task<LetterPdfResult?> BuildPdfAsync(int letterId)
        {
            var letter = await _db.CandidateLetters.AsNoTracking().Include(l => l.Candidate).FirstOrDefaultAsync(l => l.Id == letterId);
            if (letter == null) return null;

            // Drafts show today's date; once sent, the date it was issued.
            var when = letter.SentAt ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var bytes = _pdf.GeneratePdf(new LetterPdfData
            {
                Title = LetterTextService.Title(letter.Type),
                CompanyName = CompanyName,
                CompanyAddress = CompanyAddress,
                ReferenceNo = letter.ReferenceNo,
                DateText = DateTimeOffset.FromUnixTimeMilliseconds(when).ToLocalTime().ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-GB")),
                CandidateName = letter.Candidate?.Name ?? "",
                Body = letter.Body,
                SignatoryName = letter.SignatoryName,
                SignatoryTitle = letter.SignatoryTitle
            });

            var kind = letter.Type == ELetterType.Offer ? "Offer_Letter" : "Appointment_Letter";
            return new LetterPdfResult(bytes, $"{kind}_{letter.ReferenceNo}.pdf", letter.Status);
        }
    }
}
