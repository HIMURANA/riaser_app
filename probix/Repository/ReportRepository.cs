using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Product;
using ProBix.Model.Report;

namespace ProBix.Repository
{
    public class ReportRepository : IReportRepository
    {
        private readonly AppDbContext _context;

        public ReportRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<FollowUpReportDto>> GetProductFollowUpAsync(
            int? branchId = null,
            int? userId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var query =
                from p in _context.ProductFollowUp
                join u in _context.Users on p.CreatedBy equals u.Id
                let ur = _context.UserRoles.Where(r => r.UserId == u.Id).OrderBy(r => r.Id).FirstOrDefault()
                where ur != null
                select new { p, u, ur };

            // 🔹 Optional Filters
            if (branchId.HasValue)
                query = query.Where(x => _context.UserRoles.Any(r => r.UserId == x.u.Id && r.BranchId == branchId.Value));

            if (userId.HasValue)
                query = query.Where(x => x.u.Id == userId.Value);

            // Use FollowUpDate (scheduled date) for date filtering — assume stored as Unix ms
            if (fromDate.HasValue)
            {
                var fromUnix = new DateTimeOffset(fromDate.Value.Date)
                    .ToUnixTimeMilliseconds();

                query = query.Where(x => x.p.FollowUpDate >= fromUnix);
            }

            if (toDate.HasValue)
            {
                var toUnix = new DateTimeOffset(
                        toDate.Value.Date.AddDays(1).AddTicks(-1))
                    .ToUnixTimeMilliseconds();

                query = query.Where(x => x.p.FollowUpDate <= toUnix);
            }

            // =========================================================
            // CASE 1: If userId provided → DATE WISE REPORT (in-memory grouping)
            // =========================================================
            if (userId.HasValue)
            {
                // Execute SQL first; include completion flag for overdue computation
                var filteredData = await query
                    .Select(x => new
                    {
                        x.p.FollowUpDate,
                        x.p.FollowUpType,
                        // ProductFollowUp entity has "isCompleted" property (note lowercase)
                        IsCompleted = EF.Property<bool>(x.p, "isCompleted")
                    })
                    .ToListAsync();   // SQL ends here

                var result = filteredData
                    .GroupBy(x =>
                        DateTimeOffset
                            .FromUnixTimeMilliseconds(x.FollowUpDate)
                            .ToLocalTime()
                            .Date)
                    .Select(g => new FollowUpReportDto
                    {
                        ReportDate = g.Key,

                        Call = g.Count(x => x.FollowUpType == FollowUpType.Call && x.IsCompleted),
                        Meeting = g.Count(x => x.FollowUpType == FollowUpType.Meeting && x.IsCompleted),
                        Visit = g.Count(x => x.FollowUpType == FollowUpType.Visit && x.IsCompleted),
                        PictureVideo = g.Count(x => x.FollowUpType == FollowUpType.PictureAndVideo && x.IsCompleted),
                        Other = g.Count(x => x.FollowUpType == FollowUpType.Other && x.IsCompleted),

                        // Overdue: scheduled on this date, already past due, and not completed
                        Overdue = g.Count(x => !x.IsCompleted && x.FollowUpDate < nowMs)
                    })
                    .OrderBy(x => x.ReportDate)
                    .ToList();

                return result;
            }

            // =========================================================
            // CASE 2: USER WISE REPORT (Fully SQL)
            // Compute completed counts per type and overdue (scheduled within filters but not completed)
            // =========================================================
            return await query
                .GroupBy(x => new { x.u.Name, x.ur.BranchId })
                .Select(g => new FollowUpReportDto
                {
                    User = g.Key.Name,
                    BranchId = g.Key.BranchId,

                    Call = g.Count(x => x.p.FollowUpType == FollowUpType.Call && EF.Property<bool>(x.p, "isCompleted")),
                    Meeting = g.Count(x => x.p.FollowUpType == FollowUpType.Meeting && EF.Property<bool>(x.p, "isCompleted")),
                    Visit = g.Count(x => x.p.FollowUpType == FollowUpType.Visit && EF.Property<bool>(x.p, "isCompleted")),
                    PictureVideo = g.Count(x => x.p.FollowUpType == FollowUpType.PictureAndVideo && EF.Property<bool>(x.p, "isCompleted")),
                    Other = g.Count(x => x.p.FollowUpType == FollowUpType.Other && EF.Property<bool>(x.p, "isCompleted")),

                    // Overdue: scheduled in the filtered window, already past due, and not completed
                    Overdue = g.Count(x => !EF.Property<bool>(x.p, "isCompleted") && x.p.FollowUpDate < nowMs)
                })
                .OrderBy(x => x.User)
                .ToListAsync();
        }

        public async Task<List<FollowUpReportDto>> GetLeadFollowUpAsync(
           int? branchId = null,
           int? userId = null,
           DateTime? fromDate = null,
           DateTime? toDate = null)
        {
            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var query =
                from p in _context.LeadFollowUp
                join u in _context.Users on p.CreatedBy equals u.Id
                let ur = _context.UserRoles.Where(r => r.UserId == u.Id).OrderBy(r => r.Id).FirstOrDefault()
                where ur != null
                select new { p, u, ur };

            // 🔹 Optional Filters
            if (branchId.HasValue)
                query = query.Where(x => _context.UserRoles.Any(r => r.UserId == x.u.Id && r.BranchId == branchId.Value));

            if (userId.HasValue)
                query = query.Where(x => x.u.Id == userId.Value);

            // Use FollowUpDate (scheduled date) for date filtering — assume stored as Unix ms
            if (fromDate.HasValue)
            {
                var fromUnix = new DateTimeOffset(fromDate.Value.Date)
                    .ToUnixTimeMilliseconds();

                query = query.Where(x => x.p.FollowUpDate >= fromUnix);
            }

            if (toDate.HasValue)
            {
                var toUnix = new DateTimeOffset(
                        toDate.Value.Date.AddDays(1).AddTicks(-1))
                    .ToUnixTimeMilliseconds();

                query = query.Where(x => x.p.FollowUpDate <= toUnix);
            }

            // =========================================================
            // CASE 1: If userId provided → DATE WISE REPORT (in-memory grouping)
            // =========================================================
            if (userId.HasValue)
            {
                var filteredData = await query
                    .Select(x => new
                    {
                        x.p.FollowUpDate,
                        x.p.FollowUpType,
                        x.p.IsCompleted
                    })
                    .ToListAsync();   // SQL ends here

                var result = filteredData
                    .GroupBy(x =>
                        DateTimeOffset
                            .FromUnixTimeMilliseconds(x.FollowUpDate)
                            .ToLocalTime()
                            .Date)
                    .Select(g => new FollowUpReportDto
                    {
                        ReportDate = g.Key,

                        Call = g.Count(x => x.FollowUpType == FollowUpType.Call && x.IsCompleted),
                        Meeting = g.Count(x => x.FollowUpType == FollowUpType.Meeting && x.IsCompleted),
                        Visit = g.Count(x => x.FollowUpType == FollowUpType.Visit && x.IsCompleted),
                        PictureVideo = g.Count(x => x.FollowUpType == FollowUpType.PictureAndVideo && x.IsCompleted),
                        Other = g.Count(x => x.FollowUpType == FollowUpType.Other && x.IsCompleted),

                        // Overdue: scheduled on this date, already past due, and not completed
                        Overdue = g.Count(x => !x.IsCompleted && x.FollowUpDate < nowMs)
                    })
                    .OrderBy(x => x.ReportDate)
                    .ToList();

                return result;
            }

            // =========================================================
            // CASE 2: USER WISE REPORT (Fully SQL)
            // =========================================================
            return await query
                .GroupBy(x => new { x.u.Name, x.ur.BranchId })
                .Select(g => new FollowUpReportDto
                {
                    User = g.Key.Name,
                    BranchId = g.Key.BranchId,

                    Call = g.Count(x => x.p.FollowUpType == FollowUpType.Call && x.p.IsCompleted),
                    Meeting = g.Count(x => x.p.FollowUpType == FollowUpType.Meeting && x.p.IsCompleted),
                    Visit = g.Count(x => x.p.FollowUpType == FollowUpType.Visit && x.p.IsCompleted),
                    PictureVideo = g.Count(x => x.p.FollowUpType == FollowUpType.PictureAndVideo && x.p.IsCompleted),
                    Other = g.Count(x => x.p.FollowUpType == FollowUpType.Other && x.p.IsCompleted),

                    // Overdue: scheduled in the filtered window, already past due, and not completed
                    Overdue = g.Count(x => !x.p.IsCompleted && x.p.FollowUpDate < nowMs)
                })
                .OrderBy(x => x.User)
                .ToListAsync();
        }

        public async Task<List<DataEntryReportDto>> GetDataEntryReportAsync(
           int? branchId = null,
           int? userId = null,
           DateTime? fromDate = null,
           DateTime? toDate = null)
        {
            var query =
                from p in _context.ProductBasicInfo
                join u in _context.Users on p.CreatedBy equals u.Id
                let ur = _context.UserRoles.Where(r => r.UserId == u.Id).OrderBy(r => r.Id).FirstOrDefault()
                where ur != null
                select new { p, u, ur };

            if (branchId.HasValue)
                query = query.Where(x => _context.UserRoles.Any(r => r.UserId == x.u.Id && r.BranchId == branchId.Value));

            if (userId.HasValue)
            {
                query = query.Where(x => x.u.Id == userId.Value);
            }

            if (fromDate.HasValue)
            {
                var fromUnix = new DateTimeOffset(fromDate.Value.Date).ToUnixTimeMilliseconds();
                query = query.Where(x => x.p.CreatedAt >= fromUnix);
            }

            if (toDate.HasValue)
            {
                var toUnix = new DateTimeOffset(toDate.Value.Date.AddDays(1).AddTicks(-1)).ToUnixTimeMilliseconds();
                query = query.Where(x => x.p.CreatedAt <= toUnix);
            }

            if (userId.HasValue)
            {
                var filteredData = await query
                    .Select(x => x.p.CreatedAt)
                    .ToListAsync();

                return filteredData
                    .GroupBy(x => DateTimeOffset.FromUnixTimeMilliseconds(x).ToLocalTime().Date)
                    .Select(g => new DataEntryReportDto
                    {
                        ReportDate = g.Key,
                        TotalEntry = g.Count()
                    })
                    .OrderBy(x => x.ReportDate)
                    .ToList();
            }

            return await query
                .GroupBy(x => new { x.u.Name, x.ur.BranchId })
                .Select(g => new DataEntryReportDto
                {
                    User = g.Key.Name,
                    BranchId = g.Key.BranchId,
                    TotalEntry = g.Count()
                })
                .OrderBy(x => x.User)
                .ToListAsync();
        }

        public async Task<List<DataEntryReportDto>> GetLeadEntryReportAsync(
           int? branchId = null,
           int? userId = null,
           DateTime? fromDate = null,
           DateTime? toDate = null)
        {
            var query =
                from p in _context.Leads
                join u in _context.Users on p.CreatedBy equals u.Id
                let ur = _context.UserRoles.Where(r => r.UserId == u.Id).OrderBy(r => r.Id).FirstOrDefault()
                where ur != null
                select new { p, u, ur };

            if (branchId.HasValue)
                query = query.Where(x => _context.UserRoles.Any(r => r.UserId == x.u.Id && r.BranchId == branchId.Value));

            if (userId.HasValue)
            {
                query = query.Where(x => x.u.Id == userId.Value);
            }

            if (fromDate.HasValue)
            {
                var fromUnix = new DateTimeOffset(fromDate.Value.Date).ToUnixTimeMilliseconds();
                query = query.Where(x => x.p.CreatedAt >= fromUnix);
            }

            if (toDate.HasValue)
            {
                var toUnix = new DateTimeOffset(toDate.Value.Date.AddDays(1).AddTicks(-1)).ToUnixTimeMilliseconds();
                query = query.Where(x => x.p.CreatedAt <= toUnix);
            }

            if (userId.HasValue)
            {
                var filteredData = await query
                    .Select(x => x.p.CreatedAt)
                    .ToListAsync();

                return filteredData
                    .GroupBy(x => DateTimeOffset.FromUnixTimeMilliseconds(x).ToLocalTime().Date)
                    .Select(g => new DataEntryReportDto
                    {
                        ReportDate = g.Key,
                        TotalEntry = g.Count()
                    })
                    .OrderBy(x => x.ReportDate)
                    .ToList();
            }

            return await query
                .GroupBy(x => new { x.u.Name, x.ur.BranchId })
                .Select(g => new DataEntryReportDto
                {
                    User = g.Key.Name,
                    BranchId = g.Key.BranchId,
                    TotalEntry = g.Count()
                })
                .OrderBy(x => x.User)
                .ToListAsync();
        }
    }
}
