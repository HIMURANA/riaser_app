using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using ProBix.Repository;

namespace ProBix.Hubs
{
    [Authorize]
    public class TimeClockHub: Hub
    {

        private readonly AppDbContext _db;
        private readonly IRepository<ManualPunchRequest> _manualPunchRequestRepository;

        public TimeClockHub(AppDbContext db, IRepository<ManualPunchRequest> manualPunchRequestRepository)
        {
            _db = db;
            _manualPunchRequestRepository = manualPunchRequestRepository;
        }

        public override async Task OnConnectedAsync()
        {
            Console.WriteLine($"User connected: {Context.UserIdentifier}");

            var todayStart = new DateTimeOffset(DateTime.UtcNow.Date).ToUnixTimeMilliseconds();
            var todayEnd = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1)).ToUnixTimeMilliseconds();

            // Must include TimeClockEvents (breaks) — otherwise a reconnect (e.g. page refresh)
            // overwrites the live view with rows missing break data that was already approved.
            var timeSheet = await _db.TimeClock
                .Include(tc => tc.TimeClockEvents)
                .Where(tc =>
                    (tc.ClockStartTime.HasValue && tc.ClockStartTime >= todayStart && tc.ClockStartTime < todayEnd) ||
                    (tc.PreClockTime.HasValue && tc.PreClockTime >= todayStart && tc.PreClockTime < todayEnd))
                .ToListAsync();

            await Clients.Caller.SendAsync("timeclockhub:update", timeSheet);

            var pendingRequests = await _manualPunchRequestRepository.FindAsync(r =>
                r.Status == EPunchRequestStatus.Pending && r.RequestTime >= todayStart && r.RequestTime < todayEnd);

            await Clients.Caller.SendAsync("timeclockhub:requests", pendingRequests);

            if (int.TryParse(Context.UserIdentifier, out var currentUserId))
            {
                var pendingAssignmentReviews = await _db.leaves
                    .Include(l => l.User)
                    .Include(l => l.LeaveType)
                    .Where(l => l.AssignTo == currentUserId && l.IsReviewRequested && !l.IsReviewAccepted && !l.IsReviewRejected)
                    .ToListAsync();

                await Clients.Caller.SendAsync("leave:assignment-pending", pendingAssignmentReviews);
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Console.WriteLine($"User disconnected: {Context.UserIdentifier}");
            await base.OnDisconnectedAsync(exception);
        }
    }
}
