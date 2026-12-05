using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Recruitment;
using ProBix.Model.Recruitment;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.Recruitment
{
    /// The ordered hiring process of a job circular. Managed by whoever can edit job circulars.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class HiringStepController : ControllerBase
    {
        private const string ContentKey = "job_circular";

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public HiringStepController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        private IActionResult Forbidden(string action) => StatusCode(403, new { success = false, message = $"You don't have permission to {action}." });

        private static string? Validate(HiringStepRequest r)
        {
            if (string.IsNullOrWhiteSpace(r.Name)) return "Step name is required.";
            if (r.PassMark is < 0) return "Pass mark cannot be negative.";
            return null;
        }

        private static void Apply(HiringStep s, HiringStepRequest r)
        {
            s.Name = r.Name.Trim();
            s.StepType = r.StepType;
            s.PassMark = r.PassMark;
            s.ConditionNote = string.IsNullOrWhiteSpace(r.ConditionNote) ? null : r.ConditionNote.Trim();
        }

        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetByCircular([FromQuery(Name = "job_circular_id")] int jobCircularId)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view hiring steps");

                var steps = await _db.HiringSteps.AsNoTracking()
                    .Where(s => s.JobCircularId == jobCircularId)
                    .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
                    .Select(s => new
                    {
                        id = s.Id,
                        job_circular_id = s.JobCircularId,
                        name = s.Name,
                        step_type = s.StepType,
                        sort_order = s.SortOrder,
                        pass_mark = s.PassMark,
                        condition_note = s.ConditionNote,
                        // How many candidates already have progress recorded against this step.
                        candidate_count = _db.CandidateSteps.Count(c => c.HiringStepId == s.Id)
                    })
                    .ToListAsync();

                return Ok(new { success = true, data = steps });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Add([FromBody] HiringStepRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("edit hiring steps");
                if (!ModelState.IsValid) return Ok(new { success = false, message = "Invalid request data!" });

                var error = Validate(request);
                if (error != null) return Ok(new { success = false, message = error });

                if (!await _db.JobCirculars.AnyAsync(j => j.Id == request.JobCircularId))
                    return Ok(new { success = false, message = "Job circular not found!" });

                var maxOrder = await _db.HiringSteps.Where(s => s.JobCircularId == request.JobCircularId).Select(s => (int?)s.SortOrder).MaxAsync() ?? 0;

                var step = new HiringStep { JobCircularId = request.JobCircularId, SortOrder = maxOrder + 1 };
                Apply(step, request);
                _db.HiringSteps.Add(step);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = new { id = step.Id } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Update([FromBody] HiringStepRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("edit hiring steps");
                if (!ModelState.IsValid || request.Id == null) return Ok(new { success = false, message = "Invalid request data!" });

                var error = Validate(request);
                if (error != null) return Ok(new { success = false, message = error });

                var step = await _db.HiringSteps.FirstOrDefaultAsync(s => s.Id == request.Id);
                if (step == null) return Ok(new { success = false, message = "Hiring step not found!" });

                Apply(step, request);
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPost("reorder")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Reorder([FromBody] ReorderStepsRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("edit hiring steps");

                var steps = await _db.HiringSteps.Where(s => s.JobCircularId == request.JobCircularId).ToListAsync();
                if (request.OrderedIds.Count != steps.Count || request.OrderedIds.Distinct().Count() != steps.Count || steps.Any(s => !request.OrderedIds.Contains(s.Id)))
                    return Ok(new { success = false, message = "The step list is out of date. Reload and try again." });

                for (var i = 0; i < request.OrderedIds.Count; i++)
                    steps.First(s => s.Id == request.OrderedIds[i]).SortOrder = i + 1;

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
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Delete)) return Forbidden("delete hiring steps");

                var step = await _db.HiringSteps.FirstOrDefaultAsync(s => s.Id == id);
                if (step == null) return Ok(new { success = false, message = "Hiring step not found!" });

                if (await _db.CandidateSteps.AnyAsync(c => c.HiringStepId == id))
                    return Ok(new { success = false, message = "Candidates already have progress on this step, so it can't be deleted. Rename it instead." });

                _db.HiringSteps.Remove(step);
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
