using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Recruitment;
using ProBix.Model.Recruitment;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Recruitment;
using System.Security.Claims;

namespace ProBix.Controllers.Recruitment
{
    /// Offer and appointment letters: create from a candidate who passed every hiring step, edit the wording,
    /// preview the PDF, send by email / WhatsApp, and record the candidate's answer.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LetterController : ControllerBase
    {
        private const string ContentKey = "offer_letters";

        private static readonly ELetterStatus[] ActiveStatuses = { ELetterStatus.Draft, ELetterStatus.Sent, ELetterStatus.Accepted };

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly LetterDocumentService _documents;
        private readonly IEmailSender _email;
        private readonly IWhatsAppService _whatsApp;
        private readonly IWhatsAppTemplateService _templates;
        private readonly ISignedLinkService _links;
        private readonly IConfiguration _config;

        public LetterController(AppDbContext db, IMenuPermissionChecker permissions, LetterDocumentService documents, IEmailSender email,
            IWhatsAppService whatsApp, IWhatsAppTemplateService templates, ISignedLinkService links, IConfiguration config)
        {
            _db = db;
            _permissions = permissions;
            _documents = documents;
            _email = email;
            _whatsApp = whatsApp;
            _templates = templates;
            _links = links;
            _config = config;
        }

        private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private int CurrentUserId() => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

        private IActionResult Forbidden(string action) => StatusCode(403, new { success = false, message = $"You don't have permission to {action}." });

        private static IQueryable<LetterDto> Project(IQueryable<CandidateLetter> q) =>
            q.Select(l => new LetterDto
            {
                Id = l.Id,
                CandidateId = l.CandidateId,
                CandidateName = l.Candidate!.Name,
                CandidateEmail = l.Candidate.Email,
                CandidatePhone = l.Candidate.Phone,
                JobCircularCode = l.Candidate.JobCircular != null ? l.Candidate.JobCircular.Code : null,
                Type = l.Type,
                ReferenceNo = l.ReferenceNo,
                Designation = l.Designation,
                Department = l.Department,
                Salary = l.Salary,
                JoiningDate = l.JoiningDate,
                ValidUntil = l.ValidUntil,
                Body = l.Body,
                SignatoryName = l.SignatoryName,
                SignatoryTitle = l.SignatoryTitle,
                Status = l.Status,
                SentAt = l.SentAt,
                RespondedAt = l.RespondedAt,
                ResponseNote = l.ResponseNote,
                CreatedAt = l.CreatedAt
            });

        /// IDs of candidates whose every hiring step is passed or skipped (and who have at least one step).
        private IQueryable<int> FinishedCandidateIds() =>
            _db.CandidateSteps
                .GroupBy(s => s.CandidateId)
                .Where(g => g.Count() == g.Count(s => s.Status == ECandidateStepStatus.Passed || s.Status == ECandidateStepStatus.Skipped))
                .Select(g => g.Key);

        private async Task<string> NextReferenceAsync(ELetterType type)
        {
            var prefix = $"{LetterTextService.Prefix(type)}-{DateTime.Now.Year}-";
            var codes = await _db.CandidateLetters.Where(l => l.ReferenceNo.StartsWith(prefix)).Select(l => l.ReferenceNo).ToListAsync();
            var max = codes.Select(c => int.TryParse(c[prefix.Length..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
            return $"{prefix}{max + 1:D3}";
        }

        private async Task<(string Name, string? Title)> SignatoryAsync()
        {
            var userId = CurrentUserId();
            var name = await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.Name).FirstOrDefaultAsync() ?? "Human Resources";

            string? title = null;
            if (int.TryParse(User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value, out var userRoleId))
                title = await _db.UserRoles.AsNoTracking().Where(ur => ur.Id == userRoleId).Select(ur => ur.Role!.Name).FirstOrDefaultAsync();
            return (name!, title);
        }

        private string? Validate(LetterRequest r)
        {
            if (string.IsNullOrWhiteSpace(r.Designation)) return "Designation is required.";
            if (r.Salary <= 0) return "Enter the monthly salary.";
            if (r.Type == ELetterType.Offer && r.ValidUntil == null) return "Choose how long the offer is valid.";
            if (r.Type == ELetterType.Appointment && r.JoiningDate == null) return "Choose the joining date.";
            return null;
        }

        private string RenderBody(LetterRequest r, string candidateName) =>
            LetterTextService.Render(r.Type, new LetterTextContext
            {
                CandidateName = candidateName,
                Designation = r.Designation.Trim(),
                Department = r.Department,
                Salary = r.Salary,
                JoiningDate = r.JoiningDate,
                ValidUntil = r.ValidUntil,
                CompanyName = _documents.CompanyName
            });

        // ── Reading ──────────────────────────────────────────────────────────

        /// Candidates who passed every step and don't have an active offer yet — the "ready for offer" list.
        [HttpGet("ready")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Ready()
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view offer letters");

                var finished = FinishedCandidateIds();
                var withActiveOffer = _db.CandidateLetters
                    .Where(l => l.Type == ELetterType.Offer && (l.Status == ELetterStatus.Draft || l.Status == ELetterStatus.Sent || l.Status == ELetterStatus.Accepted))
                    .Select(l => l.CandidateId);

                var items = await _db.Candidates.AsNoTracking()
                    .Where(c => c.Status == ECandidateStatus.InProcess && finished.Contains(c.Id) && !withActiveOffer.Contains(c.Id))
                    .OrderBy(c => c.Name)
                    .Select(c => new ReadyCandidateDto
                    {
                        Id = c.Id,
                        Name = c.Name,
                        Email = c.Email,
                        Phone = c.Phone,
                        JobCircularId = c.JobCircularId,
                        JobCircularCode = c.JobCircular != null ? c.JobCircular.Code : null,
                        JobCircularTitle = c.JobCircular != null ? c.JobCircular.Title : null,
                        Department = c.JobCircular != null && c.JobCircular.Department != null ? c.JobCircular.Department.Name : null,
                        ExpectedSalary = c.ExpectedSalary,
                        CurrentPosition = c.CurrentPosition,
                        ExperienceYears = c.ExperienceYears
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetAll([FromQuery(Name = "candidate_id")] int? candidateId)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view offer letters");

                var query = _db.CandidateLetters.AsNoTracking();
                if (candidateId.HasValue) query = query.Where(l => l.CandidateId == candidateId);

                var items = await Project(query).OrderByDescending(l => l.CreatedAt).ToListAsync();
                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view offer letters");

                var item = await Project(_db.CandidateLetters.AsNoTracking().Where(l => l.Id == id)).FirstOrDefaultAsync();
                return item == null ? Ok(new { success = false, message = "Letter not found!" }) : Ok(new { success = true, data = item });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// The letter as a PDF (inline), for preview and download. Works for drafts too.
        [HttpGet("{id:int}/pdf")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Pdf(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view offer letters");

                var result = await _documents.BuildPdfAsync(id);
                return result == null ? NotFound(new { success = false, message = "Letter not found!" }) : File(result.Bytes, "application/pdf");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Default wording for the given details (the form calls this to fill / refresh the text box).
        [HttpPost("render")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Render([FromBody] LetterRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view offer letters");

                var name = await _db.Candidates.AsNoTracking().Where(c => c.Id == request.CandidateId).Select(c => c.Name).FirstOrDefaultAsync();
                if (name == null) return Ok(new { success = false, message = "Candidate not found!" });

                return Ok(new { success = true, data = new { body = RenderBody(request, name) } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // ── Writing ──────────────────────────────────────────────────────────

        [HttpPut]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Add([FromBody] LetterRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("create letters");
                if (!ModelState.IsValid) return Ok(new { success = false, message = "Invalid request data!" });

                var error = Validate(request);
                if (error != null) return Ok(new { success = false, message = error });

                var candidate = await _db.Candidates.FirstOrDefaultAsync(c => c.Id == request.CandidateId);
                if (candidate == null) return Ok(new { success = false, message = "Candidate not found!" });

                var existing = await _db.CandidateLetters.Where(l => l.CandidateId == candidate.Id && l.Type == request.Type && ActiveStatuses.Contains(l.Status)).AnyAsync();
                if (existing)
                    return Ok(new { success = false, message = $"This candidate already has an active {request.Type.ToString().ToLower()} letter. Withdraw it first to issue a new one." });

                if (request.Type == ELetterType.Offer)
                {
                    var finished = await FinishedCandidateIds().ContainsAsync(candidate.Id);
                    if (candidate.Status != ECandidateStatus.InProcess || !finished)
                        return Ok(new { success = false, message = "An offer can only be made to a candidate who has passed every hiring step." });
                }
                else
                {
                    var accepted = await _db.CandidateLetters.AnyAsync(l => l.CandidateId == candidate.Id && l.Type == ELetterType.Offer && l.Status == ELetterStatus.Accepted);
                    if (!accepted || candidate.Status is ECandidateStatus.Rejected or ECandidateStatus.Joined)
                        return Ok(new { success = false, message = "An appointment letter can only be issued after the candidate has accepted the offer." });
                }

                var (sigName, sigTitle) = await SignatoryAsync();
                var letter = new CandidateLetter
                {
                    CandidateId = candidate.Id,
                    Type = request.Type,
                    ReferenceNo = await NextReferenceAsync(request.Type),
                    Designation = request.Designation.Trim(),
                    Department = string.IsNullOrWhiteSpace(request.Department) ? null : request.Department.Trim(),
                    Salary = request.Salary,
                    JoiningDate = request.JoiningDate,
                    ValidUntil = request.ValidUntil,
                    Body = string.IsNullOrWhiteSpace(request.Body) ? RenderBody(request, candidate.Name) : request.Body.Trim(),
                    SignatoryName = string.IsNullOrWhiteSpace(request.SignatoryName) ? sigName : request.SignatoryName.Trim(),
                    SignatoryTitle = string.IsNullOrWhiteSpace(request.SignatoryTitle) ? sigTitle : request.SignatoryTitle.Trim(),
                    Status = ELetterStatus.Draft
                };

                _db.CandidateLetters.Add(letter);
                try
                {
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    return Ok(new { success = false, message = "Another letter was created at the same time. Please try again." });
                }

                return Ok(new { success = true, data = new { id = letter.Id, reference_no = letter.ReferenceNo } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Only drafts can be edited; once a letter has been sent, withdraw it and issue a new one.
        [HttpPatch]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Update([FromBody] LetterRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("edit letters");
                if (!ModelState.IsValid || request.Id == null) return Ok(new { success = false, message = "Invalid request data!" });

                var error = Validate(request);
                if (error != null) return Ok(new { success = false, message = error });

                var letter = await _db.CandidateLetters.Include(l => l.Candidate).FirstOrDefaultAsync(l => l.Id == request.Id);
                if (letter == null) return Ok(new { success = false, message = "Letter not found!" });
                if (letter.Status != ELetterStatus.Draft) return Ok(new { success = false, message = "A letter that has been sent can't be edited. Withdraw it and issue a new one." });

                letter.Designation = request.Designation.Trim();
                letter.Department = string.IsNullOrWhiteSpace(request.Department) ? null : request.Department.Trim();
                letter.Salary = request.Salary;
                letter.JoiningDate = request.JoiningDate;
                letter.ValidUntil = request.ValidUntil;
                letter.SignatoryName = string.IsNullOrWhiteSpace(request.SignatoryName) ? null : request.SignatoryName.Trim();
                letter.SignatoryTitle = string.IsNullOrWhiteSpace(request.SignatoryTitle) ? null : request.SignatoryTitle.Trim();
                request.Type = letter.Type;
                letter.Body = string.IsNullOrWhiteSpace(request.Body) ? RenderBody(request, letter.Candidate!.Name) : request.Body.Trim();

                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Delete)) return Forbidden("delete letters");

                var letter = await _db.CandidateLetters.FirstOrDefaultAsync(l => l.Id == id);
                if (letter == null) return Ok(new { success = false, message = "Letter not found!" });
                if (letter.Status != ELetterStatus.Draft) return Ok(new { success = false, message = "Only drafts can be deleted. Withdraw a sent letter instead." });

                _db.CandidateLetters.Remove(letter);
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // ── Sending and responses ────────────────────────────────────────────

        [HttpPost("{id:int}/send")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Send(int id, [FromBody] LetterSendRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("send letters");
                if (!request.Email && !request.WhatsApp) return Ok(new { success = false, message = "Choose email, WhatsApp, or both." });

                var letter = await _db.CandidateLetters.Include(l => l.Candidate).FirstOrDefaultAsync(l => l.Id == id);
                if (letter == null) return Ok(new { success = false, message = "Letter not found!" });
                if (letter.Status is not (ELetterStatus.Draft or ELetterStatus.Sent))
                    return Ok(new { success = false, message = $"A {letter.Status.ToString().ToLower()} letter can't be sent." });

                var candidate = letter.Candidate!;
                var title = LetterTextService.Title(letter.Type);
                var company = string.IsNullOrWhiteSpace(_documents.CompanyName) ? "our company" : _documents.CompanyName;
                var results = new List<object>();
                var anyOk = false;

                if (request.Email)
                {
                    var (ok, message) = await SendEmailAsync(letter, candidate, title, company);
                    anyOk |= ok;
                    results.Add(new { channel = "Email", ok, message });
                }

                if (request.WhatsApp)
                {
                    var (ok, message) = await SendWhatsAppAsync(letter, candidate, title);
                    anyOk |= ok;
                    results.Add(new { channel = "WhatsApp", ok, message });
                }

                if (anyOk)
                {
                    letter.Status = ELetterStatus.Sent;
                    letter.SentAt ??= NowMs();
                    if (letter.Type == ELetterType.Offer && candidate.Status is ECandidateStatus.InProcess or ECandidateStatus.Applied)
                        candidate.Status = ECandidateStatus.Offered;
                }

                await _db.SaveChangesAsync(); // also stores the contact-log rows added above
                return Ok(new { success = anyOk, results, message = anyOk ? null : "The letter could not be sent." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private async Task<(bool Ok, string Message)> SendEmailAsync(CandidateLetter letter, Candidate candidate, string title, string company)
        {
            if (string.IsNullOrWhiteSpace(candidate.Email)) return (false, "The candidate has no email address.");
            if (!_email.IsConfigured) return (false, "Email sending is not set up on the server (Smtp settings).");

            var pdf = await _documents.BuildPdfAsync(letter.Id);
            if (pdf == null) return (false, "Could not generate the PDF.");

            var me = await _db.Users.AsNoTracking().Where(u => u.Id == CurrentUserId()).Select(u => new { u.Name, u.Email }).FirstOrDefaultAsync();
            var subject = $"{title} – {letter.Designation} | {company}";
            var body = $"Dear {candidate.Name},\n\nPlease find attached your {title.ToLower()} for the position of {letter.Designation} at {company}.\n\n" +
                       "Please review it, sign the acceptance section and return a copy, or reply to this email to confirm.\n\n" +
                       $"Best regards,\n{letter.SignatoryName ?? me?.Name ?? "HR Team"}";

            var (ok, error) = await _email.SendAsync(candidate.Email, candidate.Name, subject, body, me?.Email, me?.Name, new MailAttachment(pdf.FileName, pdf.Bytes));

            _db.CandidateMessages.Add(new CandidateMessage
            {
                CandidateId = candidate.Id,
                Channel = EMessageChannel.Email,
                Status = ok ? EMessageStatus.Sent : EMessageStatus.Failed,
                ToAddress = candidate.Email,
                Subject = $"{title} {letter.ReferenceNo}",
                Body = body,
                Error = error
            });

            return ok ? (true, "Sent by email with the PDF attached.") : (false, error ?? "The email could not be sent.");
        }

        private async Task<(bool Ok, string Message)> SendWhatsAppAsync(CandidateLetter letter, Candidate candidate, string title)
        {
            var msisdn = PhoneNumberHelper.ToBangladeshiMsisdn(candidate.Phone);
            if (msisdn == null) return (false, "The candidate has no valid phone number.");
            if (!_templates.CanSend) return (false, "WhatsApp sending is turned off for recruitment (or not configured on the server).");
            if (string.IsNullOrWhiteSpace(_config["PublicApi:BaseUrl"])) return (false, "PublicApi:BaseUrl is not set, so a download link can't be created.");

            var def = _templates.Find(letter.Type == ELetterType.Offer ? "hr_offer_letter" : "hr_appointment_letter");
            if (def == null) return (false, "The WhatsApp letter template is missing.");

            var values = new Dictionary<string, string>
            {
                ["candidate_name"] = candidate.Name,
                ["designation"] = letter.Designation,
                ["letter_link"] = _links.BuildLetterPdfLink(letter.Id)
            };

            var (ok, error) = await _whatsApp.SendTemplateDetailedAsync(msisdn, def.Name, _templates.Parameters(def, values), languageCode: def.Language);

            _db.CandidateMessages.Add(new CandidateMessage
            {
                CandidateId = candidate.Id,
                Channel = EMessageChannel.WhatsApp,
                Status = ok ? EMessageStatus.Sent : EMessageStatus.Failed,
                ToAddress = candidate.Phone,
                Subject = $"{title} {letter.ReferenceNo}",
                Body = _templates.Render(def, values),
                Error = error
            });

            return ok ? (true, "Sent on WhatsApp with a download link.") : (false, error ?? "WhatsApp could not send the message.");
        }

        /// HR records the candidate's answer (they replied, or returned the signed copy).
        [HttpPost("{id:int}/respond")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Respond(int id, [FromBody] LetterRespondRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("update letters");
                if (request.Status is not (ELetterStatus.Accepted or ELetterStatus.Declined)) return Ok(new { success = false, message = "The answer must be Accepted or Declined." });

                var letter = await _db.CandidateLetters.Include(l => l.Candidate).FirstOrDefaultAsync(l => l.Id == id);
                if (letter == null) return Ok(new { success = false, message = "Letter not found!" });
                if (letter.Status != ELetterStatus.Sent) return Ok(new { success = false, message = "Only a letter that has been sent can be answered." });

                letter.Status = request.Status;
                letter.RespondedAt = NowMs();
                letter.ResponseNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

                if (request.Status == ELetterStatus.Declined)
                    letter.Candidate!.Status = ECandidateStatus.Rejected;

                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Takes a sent or accepted letter back. The candidate's public link stops working immediately.
        [HttpPost("{id:int}/withdraw")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Withdraw(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("withdraw letters");

                var letter = await _db.CandidateLetters.Include(l => l.Candidate).FirstOrDefaultAsync(l => l.Id == id);
                if (letter == null) return Ok(new { success = false, message = "Letter not found!" });
                if (letter.Status is not (ELetterStatus.Sent or ELetterStatus.Accepted)) return Ok(new { success = false, message = "Only a sent or accepted letter can be withdrawn." });

                if (letter.Type == ELetterType.Offer && await _db.CandidateLetters.AnyAsync(l => l.CandidateId == letter.CandidateId && l.Type == ELetterType.Appointment && ActiveStatuses.Contains(l.Status)))
                    return Ok(new { success = false, message = "Withdraw the appointment letter first." });

                letter.Status = ELetterStatus.Withdrawn;
                if (letter.Type == ELetterType.Offer && letter.Candidate!.Status == ECandidateStatus.Offered)
                    letter.Candidate.Status = ECandidateStatus.InProcess;

                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
