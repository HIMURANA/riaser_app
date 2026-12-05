using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using System.Security.Claims;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    [SelfService("the caller's own notifications")]
    public class NotificationController : ControllerBase
    {
        private readonly AppDbContext _db;

        public NotificationController(AppDbContext db)
        {
            _db = db;
        }

        // GET /api/Notification?userId=&unreadOnly=false&take=50
        [HttpGet]
        public async Task<IActionResult> GetNotifications([FromQuery] int userId, [FromQuery] bool unreadOnly = false, [FromQuery] int take = 50)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null || tokenUserIdStr != userId.ToString())
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var query = _db.Notifications.Where(n => n.UserId == userId);
                if (unreadOnly) query = query.Where(n => !n.IsRead);

                var notifications = await query
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(take)
                    .ToListAsync();

                return Ok(new { success = true, data = notifications });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // GET /api/Notification/unread-count?userId=
        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount([FromQuery] int userId)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null || tokenUserIdStr != userId.ToString())
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var count = await _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
                return Ok(new { success = true, data = count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // PUT /api/Notification/{id}/read
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null) return Unauthorized(new { success = false });

                var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id);
                if (notification == null) return Ok(new { success = false, message = "Notification not found." });

                if (notification.UserId.ToString() != tokenUserIdStr)
                    return Ok(new { success = false, message = "This notification does not belong to you." });

                if (!notification.IsRead)
                {
                    notification.IsRead = true;
                    notification.ReadAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    await _db.SaveChangesAsync();
                }

                return Ok(new { success = true, data = notification });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // PUT /api/Notification/read-all?userId=
        [HttpPut("read-all")]
        public async Task<IActionResult> MarkAllAsRead([FromQuery] int userId)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null || tokenUserIdStr != userId.ToString())
                    return Unauthorized(new { success = false });

                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
                foreach (var n in unread)
                {
                    n.IsRead = true;
                    n.ReadAt = now;
                }
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = unread.Count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
