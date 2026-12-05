using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Media;
using ProBix.Service.Media;
using System.ComponentModel.DataAnnotations;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.Media
{
    /// SEO's "posts to publish" queue: every finished photo / video edit, to be posted on social media or skipped.
    /// Permission (ad_campaign) and the rules live in IMediaPublishService.
    [Route("api/media-publish")]
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class MediaPublishController : ControllerBase
    {
        private readonly IMediaPublishService _publish;
        private readonly ILogger<MediaPublishController> _logger;

        public MediaPublishController(IMediaPublishService publish, ILogger<MediaPublishController> logger)
        {
            _publish = publish;
            _logger = logger;
        }

        public class PostedBody
        {
            /// Bit mask of MediaPublishPlatform.
            public int Platforms { get; set; }
            /// Platform value -> post URL. Optional.
            public Dictionary<string, string>? Links { get; set; }
            [MaxLength(500)] public string? Note { get; set; }
        }

        public class SkipBody
        {
            [Required, MaxLength(500)] public string Reason { get; set; } = string.Empty;
        }

        [HttpGet]
        public Task<IActionResult> GetList([FromQuery] MediaPublishStatus status = MediaPublishStatus.Pending, [FromQuery] int take = 50) =>
            Run(async () => (object)await _publish.ListAsync(User, status, take));

        [HttpPost("{id:int}/posted")]
        public Task<IActionResult> MarkPosted(int id, [FromBody] PostedBody body) => Run(async () =>
        {
            await _publish.MarkPostedAsync(User, id, (MediaPublishPlatform)body.Platforms, body.Links, body.Note);
            return (object)new { id };
        });

        [HttpPost("{id:int}/skip")]
        public Task<IActionResult> Skip(int id, [FromBody] SkipBody body) => Run(async () =>
        {
            await _publish.SkipAsync(User, id, body.Reason);
            return (object)new { id };
        });

        [HttpPost("{id:int}/reopen")]
        public Task<IActionResult> Reopen(int id) => Run(async () =>
        {
            await _publish.ReopenAsync(User, id);
            return (object)new { id };
        });

        private async Task<IActionResult> Run(Func<Task<object>> action)
        {
            try
            {
                return Ok(new { success = true, data = await action() });
            }
            catch (MediaWorkflowException ex)
            {
                return StatusCode(ex.StatusCode, new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Media publish API failed");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
