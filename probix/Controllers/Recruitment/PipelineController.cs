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
    /// A candidate's journey through the hiring steps of their circular: start, schedule, record results,
    /// and the contact log (email / WhatsApp / call).
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PipelineController : ControllerBase
    {
        private const string PipelineKey = "hiring_pipeline";
        private const string ScheduleKey = "interview_schedule";

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IEmailSender _email;
        private readonly IWhatsAppService _whatsApp;
        private readonly IWhatsAppTemplateService _templates;

        public PipelineController(AppDbContext db, IMenuPermissionChecker permissions, IEmailSender email, IWhatsAppService whatsApp, IWhatsAppTemplateService templates)
        {
            _db = db;
            _permissions = permissions;
            _email = email;
            _whatsApp = whatsApp;
            _templates = templates;
        }

        private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private int CurrentUserId() => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

        private IActionResult Forbidden(string action) => StatusCode(403, new { success = false, message = $"You don't have permission to {action}." });

        private static bool IsDone(ECandidateStepStatus s) => s is ECandidateStepStatus.Passed or ECandidateStepStatus.Skipped;

        private static CandidateStepDto ToDto(CandidateStep cs) => new()
        {
            Id = cs.Id,
            CandidateId = cs.CandidateId,
            HiringStepId = cs.HiringStepId,
            StepName = cs.HiringStep!.Name,
            StepType = cs.HiringStep.StepType,
            SortOrder = cs.HiringStep.SortOrder,
            PassMark = cs.HiringStep.PassMark,
            ConditionNote = cs.HiringStep.ConditionNote,
            Status = cs.Status,
            ScheduledAt = cs.ScheduledAt,
            Venue = cs.Venue,
            Interviewer = cs.Interviewer,
            Score = cs.Score,
            Remark = cs.Remark,
            DecidedAt = cs.DecidedAt
        };

        /// Loads a candidate step with its step definition, plus its siblings so ordering rules can be checked.
        private async Task<(CandidateStep? Step, List<CandidateStep> Siblings)> LoadStepAsync(int id)
        {
            var step = await _db.CandidateSteps.Include(s => s.HiringStep).Include(s => s.Candidate).FirstOrDefaultAsync(s => s.Id == id);
            if (step == null) return (null, new());
            var siblings = await _db.CandidateSteps.Include(s => s.HiringStep).Where(s => s.CandidateId == step.CandidateId).ToListAsync();
            return (step, siblings);
        }

        /// Results are recorded in order: every earlier step must already be passed or skipped.
        private static string? EarlierStepPending(CandidateStep step, List<CandidateStep> siblings)
        {
            var blocker = siblings
                .Where(s => s.Id != step.Id && s.HiringStep!.SortOrder < step.HiringStep!.SortOrder && !IsDone(s.Status))
                .OrderBy(s => s.HiringStep!.SortOrder)
                .FirstOrDefault();
            return blocker == null ? null : $"Complete \"{blocker.HiringStep!.Name}\" first.";
        }

        // ── Board ────────────────────────────────────────────────────────────

        [HttpGet("board")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Board([FromQuery(Name = "job_circular_id")] int jobCircularId)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Read)) return Forbidden("view the hiring pipeline");

                var steps = await _db.HiringSteps.AsNoTracking().Where(s => s.JobCircularId == jobCircularId)
                    .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
                    .Select(s => new { id = s.Id, name = s.Name, step_type = s.StepType, sort_order = s.SortOrder, pass_mark = s.PassMark })
                    .ToListAsync();

                var candidates = await _db.Candidates.AsNoTracking()
                    .Where(c => c.JobCircularId == jobCircularId && c.Status != ECandidateStatus.Rejected)
                    .Select(c => new { c.Id, c.Name, c.Phone, c.Email, c.Status, c.CurrentPosition, c.ExperienceYears })
                    .ToListAsync();

                var ids = candidates.Select(c => c.Id).ToList();
                var progress = await _db.CandidateSteps.AsNoTracking().Include(s => s.HiringStep)
                    .Where(s => ids.Contains(s.CandidateId)).ToListAsync();
                var byCandidate = progress.GroupBy(p => p.CandidateId).ToDictionary(g => g.Key, g => g.OrderBy(p => p.HiringStep!.SortOrder).ToList());

                var cards = candidates.Select(c =>
                {
                    byCandidate.TryGetValue(c.Id, out var list);
                    list ??= new();
                    var current = list.FirstOrDefault(p => !IsDone(p.Status));
                    // column: not_started | a step id | completed
                    var column = list.Count == 0 ? "not_started" : current == null ? "completed" : current.HiringStepId.ToString();
                    return new
                    {
                        id = c.Id,
                        name = c.Name,
                        phone = c.Phone,
                        email = c.Email,
                        status = c.Status,
                        current_position = c.CurrentPosition,
                        experience_years = c.ExperienceYears,
                        column,
                        steps_total = list.Count,
                        steps_done = list.Count(p => IsDone(p.Status)),
                        current_step_status = current?.Status,
                        scheduled_at = current?.ScheduledAt
                    };
                }).OrderBy(c => c.scheduled_at ?? long.MaxValue).ThenBy(c => c.name).ToList();

                var rejected = await _db.Candidates.CountAsync(c => c.JobCircularId == jobCircularId && c.Status == ECandidateStatus.Rejected);

                return Ok(new { success = true, data = new { steps, candidates = cards, rejected_count = rejected } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // ── A candidate's steps ──────────────────────────────────────────────

        [HttpGet("candidate/{candidateId:int}/steps")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> CandidateSteps(int candidateId)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Read)) return Forbidden("view the hiring pipeline");

                var steps = await _db.CandidateSteps.AsNoTracking().Include(s => s.HiringStep)
                    .Where(s => s.CandidateId == candidateId).ToListAsync();

                return Ok(new { success = true, data = steps.OrderBy(s => s.HiringStep!.SortOrder).Select(ToDto) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Starts the hiring process, or adds steps that were added to the circular after it started. Safe to repeat.
        [HttpPost("candidate/{candidateId:int}/start")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Start(int candidateId)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Write)) return Forbidden("manage the hiring pipeline");

                var candidate = await _db.Candidates.FirstOrDefaultAsync(c => c.Id == candidateId);
                if (candidate == null) return Ok(new { success = false, message = "Candidate not found!" });
                if (candidate.JobCircularId == null) return Ok(new { success = false, message = "Assign this candidate to a job circular first." });
                if (candidate.Status == ECandidateStatus.Rejected) return Ok(new { success = false, message = "This candidate is rejected. Change their status first." });

                var circularSteps = await _db.HiringSteps.Where(s => s.JobCircularId == candidate.JobCircularId).ToListAsync();
                if (circularSteps.Count == 0)
                    return Ok(new { success = false, message = "This job circular has no hiring steps yet. Add them on the circular page first." });

                var existing = await _db.CandidateSteps.Where(s => s.CandidateId == candidateId).Select(s => s.HiringStepId).ToListAsync();
                var missing = circularSteps.Where(s => !existing.Contains(s.Id)).ToList();

                foreach (var s in missing)
                    _db.CandidateSteps.Add(new CandidateStep { CandidateId = candidateId, HiringStepId = s.Id, Status = ECandidateStepStatus.Pending });

                if (candidate.Status == ECandidateStatus.Applied) candidate.Status = ECandidateStatus.InProcess;

                await _db.SaveChangesAsync();
                return Ok(new { success = true, added = missing.Count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch("step/{id:int}/schedule")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Schedule(int id, [FromBody] ScheduleStepRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Write)) return Forbidden("manage the hiring pipeline");
                if (request.ScheduledAt == null) return Ok(new { success = false, message = "Choose a date and time." });

                var (step, _) = await LoadStepAsync(id);
                if (step == null) return Ok(new { success = false, message = "Step not found!" });
                if (step.Status is ECandidateStepStatus.Passed or ECandidateStepStatus.Failed or ECandidateStepStatus.Skipped)
                    return Ok(new { success = false, message = "This step already has a result. Reset it before rescheduling." });
                if (step.Candidate!.Status == ECandidateStatus.Rejected)
                    return Ok(new { success = false, message = "This candidate is rejected." });

                step.ScheduledAt = request.ScheduledAt;
                step.Venue = string.IsNullOrWhiteSpace(request.Venue) ? null : request.Venue.Trim();
                step.Interviewer = string.IsNullOrWhiteSpace(request.Interviewer) ? null : request.Interviewer.Trim();
                step.Status = ECandidateStepStatus.Scheduled;
                if (step.Candidate.Status == ECandidateStatus.Applied) step.Candidate.Status = ECandidateStatus.InProcess;

                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch("step/{id:int}/result")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Result(int id, [FromBody] StepResultRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Write)) return Forbidden("manage the hiring pipeline");
                if (!ModelState.IsValid) return Ok(new { success = false, message = "Invalid request data!" });

                var (step, siblings) = await LoadStepAsync(id);
                if (step == null) return Ok(new { success = false, message = "Step not found!" });

                var blocked = EarlierStepPending(step, siblings);
                if (blocked != null) return Ok(new { success = false, message = blocked });

                var passMark = step.HiringStep!.PassMark;

                // The pass mark decides when no explicit outcome is given.
                var outcome = request.Outcome;
                if (outcome is not (null or ECandidateStepStatus.Passed or ECandidateStepStatus.Failed))
                    return Ok(new { success = false, message = "The outcome must be Passed or Failed." });
                if (outcome == null)
                {
                    if (passMark.HasValue && request.Score.HasValue)
                        outcome = request.Score >= passMark ? ECandidateStepStatus.Passed : ECandidateStepStatus.Failed;
                    else
                        return Ok(new { success = false, message = "Choose Passed or Failed." });
                }

                // Pass condition: a step with a pass mark can only be passed with a score that reaches it.
                if (outcome == ECandidateStepStatus.Passed && passMark.HasValue)
                {
                    if (!request.Score.HasValue)
                        return Ok(new { success = false, message = $"Enter the score — this step needs at least {passMark:0.##} to pass." });
                    if (request.Score < passMark)
                        return Ok(new { success = false, message = $"A score of {request.Score:0.##} is below the pass mark of {passMark:0.##}. Record the step as Failed, or correct the score." });
                }

                step.Status = outcome!.Value;
                step.Score = request.Score;
                step.Remark = string.IsNullOrWhiteSpace(request.Remark) ? null : request.Remark.Trim();
                step.DecidedBy = CurrentUserId();
                step.DecidedAt = NowMs();

                var candidate = step.Candidate!;
                if (outcome == ECandidateStepStatus.Failed) candidate.Status = ECandidateStatus.Rejected;
                else if (candidate.Status == ECandidateStatus.Applied) candidate.Status = ECandidateStatus.InProcess;

                await _db.SaveChangesAsync();

                var allDone = siblings.All(s => s.Id == step.Id ? IsDone(step.Status) : IsDone(s.Status));
                return Ok(new { success = true, all_steps_passed = outcome == ECandidateStepStatus.Passed && allDone, candidate_rejected = outcome == ECandidateStepStatus.Failed });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch("step/{id:int}/skip")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Skip(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Write)) return Forbidden("manage the hiring pipeline");

                var (step, siblings) = await LoadStepAsync(id);
                if (step == null) return Ok(new { success = false, message = "Step not found!" });

                var blocked = EarlierStepPending(step, siblings);
                if (blocked != null) return Ok(new { success = false, message = blocked });

                step.Status = ECandidateStepStatus.Skipped;
                step.DecidedBy = CurrentUserId();
                step.DecidedAt = NowMs();
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Undo a result so it can be re-recorded. A candidate rejected only because of this step is reopened.
        [HttpPatch("step/{id:int}/reset")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Reset(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Write)) return Forbidden("manage the hiring pipeline");

                var (step, siblings) = await LoadStepAsync(id);
                if (step == null) return Ok(new { success = false, message = "Step not found!" });

                var wasFailed = step.Status == ECandidateStepStatus.Failed;
                step.Status = step.ScheduledAt.HasValue ? ECandidateStepStatus.Scheduled : ECandidateStepStatus.Pending;
                step.Score = null;
                step.Remark = null;
                step.DecidedBy = null;
                step.DecidedAt = null;

                var candidate = step.Candidate!;
                if (wasFailed && candidate.Status == ECandidateStatus.Rejected && !siblings.Any(s => s.Id != step.Id && s.Status == ECandidateStepStatus.Failed))
                    candidate.Status = ECandidateStatus.InProcess;

                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // ── Schedule ─────────────────────────────────────────────────────────

        /// Everything currently scheduled and not yet decided, earliest first. The UI groups it into overdue / today / upcoming.
        [HttpGet("schedule")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetSchedule()
        {
            try
            {
                if (!await _permissions.HasAsync(User, ScheduleKey, EPermissionType.Read)) return Forbidden("view the interview schedule");

                var items = await _db.CandidateSteps.AsNoTracking()
                    .Where(s => s.Status == ECandidateStepStatus.Scheduled && s.ScheduledAt != null && s.Candidate!.Status != ECandidateStatus.Rejected)
                    .OrderBy(s => s.ScheduledAt)
                    .Take(500)
                    .Select(s => new ScheduleItemDto
                    {
                        CandidateStepId = s.Id,
                        CandidateId = s.CandidateId,
                        CandidateName = s.Candidate!.Name,
                        CandidatePhone = s.Candidate.Phone,
                        JobCircularCode = s.Candidate.JobCircular != null ? s.Candidate.JobCircular.Code : null,
                        JobCircularTitle = s.Candidate.JobCircular != null ? s.Candidate.JobCircular.Title : null,
                        StepName = s.HiringStep!.Name,
                        StepType = s.HiringStep.StepType,
                        ScheduledAt = s.ScheduledAt!.Value,
                        Venue = s.Venue,
                        Interviewer = s.Interviewer
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // ── Contact log ──────────────────────────────────────────────────────

        [HttpGet("candidate/{candidateId:int}/messages")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Messages(int candidateId)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Read)) return Forbidden("view the hiring pipeline");

                var items = await _db.CandidateMessages.AsNoTracking()
                    .Where(m => m.CandidateId == candidateId)
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => new
                    {
                        id = m.Id,
                        channel = m.Channel,
                        status = m.Status,
                        to_address = m.ToAddress,
                        subject = m.Subject,
                        body = m.Body,
                        error = m.Error,
                        candidate_step_id = m.CandidateStepId,
                        created_by = m.CreatedBy,
                        created_at = m.CreatedAt
                    })
                    .ToListAsync();

                var userIds = items.Select(i => i.created_by).Distinct().ToList();
                var names = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);

                return Ok(new { success = true, data = items.Select(i => new { i.id, i.channel, i.status, i.to_address, i.subject, i.body, i.error, i.candidate_step_id, i.created_at, sent_by = names.GetValueOrDefault(i.created_by) }) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Email: sent by the system (send=true) or just recorded (send=false). WhatsApp and Call are always recorded —
        /// HR makes the contact themselves (wa.me / phone) and logs what was said.
        [HttpPost("candidate/{candidateId:int}/messages")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> SendMessage(int candidateId, [FromBody] SendMessageRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, PipelineKey, EPermissionType.Write)) return Forbidden("contact candidates");
                if (!ModelState.IsValid) return Ok(new { success = false, message = "Invalid request data!" });

                var candidate = await _db.Candidates.AsNoTracking().Include(c => c.JobCircular).FirstOrDefaultAsync(c => c.Id == candidateId);
                if (candidate == null) return Ok(new { success = false, message = "Candidate not found!" });

                // A template send builds its own text, so only the other paths need a typed body.
                var templateSend = request.Channel == EMessageChannel.WhatsApp && request.Send;
                if (!templateSend && string.IsNullOrWhiteSpace(request.Body))
                    return Ok(new { success = false, message = request.Channel == EMessageChannel.Call ? "Add a note about the call." : "Write a message first." });

                var message = new CandidateMessage
                {
                    CandidateId = candidateId,
                    CandidateStepId = request.CandidateStepId,
                    Channel = request.Channel,
                    Subject = string.IsNullOrWhiteSpace(request.Subject) ? null : request.Subject.Trim(),
                    Body = request.Body?.Trim(),
                    Status = EMessageStatus.Logged
                };

                switch (request.Channel)
                {
                    case EMessageChannel.Email:
                        if (string.IsNullOrWhiteSpace(candidate.Email)) return Ok(new { success = false, message = "This candidate has no email address." });
                        if (string.IsNullOrWhiteSpace(message.Subject)) return Ok(new { success = false, message = "Add a subject." });
                        message.ToAddress = candidate.Email;

                        if (request.Send)
                        {
                            if (!_email.IsConfigured)
                                return Ok(new { success = false, not_configured = true, message = "Email sending is not set up on the server yet. Open it in your mail app instead and record it here." });

                            var me = await _db.Users.AsNoTracking().Where(u => u.Id == CurrentUserId()).Select(u => new { u.Name, u.Email }).FirstOrDefaultAsync();
                            var (ok, error) = await _email.SendAsync(candidate.Email, candidate.Name, message.Subject!, message.Body!, me?.Email, me?.Name);
                            message.Status = ok ? EMessageStatus.Sent : EMessageStatus.Failed;
                            message.Error = error;
                        }
                        break;

                    case EMessageChannel.WhatsApp:
                        message.ToAddress = candidate.Phone;
                        if (request.Send)
                        {
                            // Sent through the WhatsApp Cloud API. Candidates are new contacts, so only approved templates are allowed.
                            if (!_templates.CanSend) return Ok(new { success = false, message = "WhatsApp sending is turned off for recruitment (or not configured on the server)." });

                            var def = request.WhatsAppTemplate == null ? null : _templates.Find(request.WhatsAppTemplate);
                            if (def is { InComposer: false }) def = null; // letter templates are sent from the Offer Letters screen only
                            if (def == null) return Ok(new { success = false, message = "Choose a WhatsApp template." });

                            var msisdn = PhoneNumberHelper.ToBangladeshiMsisdn(candidate.Phone);
                            if (msisdn == null) return Ok(new { success = false, message = "This candidate has no valid phone number." });

                            var values = new Dictionary<string, string>(request.Variables ?? new(), StringComparer.Ordinal)
                            {
                                ["candidate_name"] = candidate.Name,
                                ["job_title"] = candidate.JobCircular?.Title ?? "the position"
                            };
                            var missing = def.Variables.Where(v => !values.TryGetValue(v, out var x) || string.IsNullOrWhiteSpace(x)).ToList();
                            if (missing.Count > 0)
                                return Ok(new { success = false, message = "Fill in: " + string.Join(", ", missing.Select(m => m.Replace('_', ' '))) + "." });

                            var (ok, error) = await _whatsApp.SendTemplateDetailedAsync(msisdn, def.Name, _templates.Parameters(def, values), languageCode: def.Language);
                            message.Subject = def.Label;
                            message.Body = _templates.Render(def, values);
                            message.Status = ok ? EMessageStatus.Sent : EMessageStatus.Failed;
                            message.Error = error;
                        }
                        break;

                    case EMessageChannel.Call:
                        message.ToAddress = candidate.Phone;
                        break;
                }

                _db.CandidateMessages.Add(message);
                await _db.SaveChangesAsync();

                if (message.Status == EMessageStatus.Failed)
                    return Ok(new { success = false, message = (request.Channel == EMessageChannel.WhatsApp ? "WhatsApp could not send the message: " : "The email could not be sent: ") + message.Error });

                return Ok(new { success = true, status = message.Status });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
