using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Lead;
using ProBix.Entity.Product;
using ProBix.Model.Lead.Dto;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Repository
{
    public class LeadRepository : ILeadRepository
    {
        private readonly AppDbContext _context;

        public LeadRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<LeadDto>> GetLead(
            UserRole userRole,
            PurposeType? purpose,
            LeadActivityStatus? status,
            string? source,
            string? customerCareId,
            string? seller,
            LeadListFilter? filter = null
            )
        {
            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var me = userRole.UserId;
            // Visibility comes from the role's permissions: data scope of Lead Manage, and for "own" whether the role is in the
            // sales advisor pool (own = assigned panel) or not (own = leads they entered).
            var access = await RowAccess.ForAsync(_context, userRole, AccessKeys.LeadManage, AccessKeys.PoolSalesAdvisor);
            var isSeller = access.IsOwn && access.InPool;
            var isCareExec = access.IsOwn && !access.InPool;
            var branchUsers = access.IsBranch ? access.BranchUsers(_context) : null;
            const int missed = (int)ELeadFollowUpSlaStatus.Missed;

            // Filters that only need the lead itself go before the projection, so EF keeps the SQL simple.
            var leads = _context.Leads.AsNoTracking();
            leads = access.ApplyPurposeToLeads(leads); // business lines (purpose_sell / rent / land)

            // Customer care / marketing executives see the leads they entered, in every state.
            if (isCareExec) leads = leads.Where(l => l.CreatedBy == me);
            if (purpose.HasValue) leads = leads.Where(l => l.ClientRequirment.Purpose == purpose.Value);
            if (int.TryParse(customerCareId, out var creatorId)) leads = leads.Where(l => l.CreatedBy == creatorId);
            // Date filter: only apply when no search term is present (search should find old leads too).
            var hasSearch = !string.IsNullOrWhiteSpace(filter?.Search);
            if (!hasSearch)
            {
                if (filter?.From != null) { var from = filter.From.Value; leads = leads.Where(l => l.CreatedAt >= from); }
                if (filter?.To != null) { var to = filter.To.Value; leads = leads.Where(l => l.CreatedAt < to); }
            }

            var baseQuery = leads.Select(l => new
            {
                Lead = l,
                LatestActivity = l.leadActivities
                    .OrderByDescending(a => a.CreatedAt)
                    .Select(a => new { a.Id, a.LeadId, Status = (int)a.Status, a.ActivityAt, a.Remarks, a.CreatedBy, a.CreatedAt })
                    .FirstOrDefault(),
                Assign = l.leadActivities
                    .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                    .OrderByDescending(a => a.CreatedAt)
                    .Select(a => new { a.Id, a.LeadId, Status = (int)a.Status, a.AssignTo, a.ActivityAt, a.Remarks, a.CreatedBy, a.CreatedAt })
                    .FirstOrDefault(),
                // Current assignment's follow-up deadline (latest row = latest assignment).
                SlaDueAt = _context.LeadFollowUpSla.Where(s => s.LeadId == l.Id).OrderByDescending(s => s.AssignedAt).Select(s => (long?)s.DueAt).FirstOrDefault(),
                SlaStatus = _context.LeadFollowUpSla.Where(s => s.LeadId == l.Id).OrderByDescending(s => s.AssignedAt).Select(s => (int?)s.Status).FirstOrDefault(),
                // Oldest scheduled follow-up that is still open although its time has passed. The call center's junk-review
                // call is not the seller's follow-up, so it is left out here and below.
                OverdueAt = _context.LeadFollowUp.Where(f => f.LeadId == l.Id && !f.IsCompleted && f.FollowUpDate < nowMs && !_context.LeadJunkRequests.Any(r => r.FollowUpId == f.Id)).OrderBy(f => f.FollowUpDate).Select(f => (long?)f.FollowUpDate).FirstOrDefault(),
                HasOpenFollowUp = _context.LeadFollowUp.Any(f => f.LeadId == l.Id && !f.IsCompleted && !_context.LeadJunkRequests.Any(r => r.FollowUpId == f.Id)),
                JunkPending = _context.LeadJunkRequests.Any(r => r.LeadId == l.Id && r.Status == ELeadJunkRequestStatus.Pending),
                // The caller was assigned this lead at some point (it stays in their panel after a transfer).
                EverMine = l.leadActivities.Any(a => a.AssignTo == me && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer)),
            });

            // A sales advisor's panel = leads assigned to them (also after the first follow-up was missed, shown read-only so the
            // lead is never lost from their list), leads transferred away (read-only), and unassigned leads.
            if (isSeller)
                baseQuery = baseQuery.Where(x => x.Assign == null || x.Assign.AssignTo == me || x.EverMine);

            // Branch scope: leads entered by, or currently assigned to, someone holding a role in the caller's branch.
            if (branchUsers != null)
                baseQuery = baseQuery.Where(x => branchUsers.Contains(x.Lead.CreatedBy) || (x.Assign != null && x.Assign.AssignTo != null && branchUsers.Contains(x.Assign.AssignTo.Value)));

            if (int.TryParse(seller, out var sellerId))
                baseQuery = baseQuery.Where(x => x.Assign != null && x.Assign.AssignTo == sellerId);

            // The lead list's own states (new / assigned / missed / junk / all) replace the single-stage status filter.
            var state = filter?.State?.Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(state))
            {
                switch (state)
                {
                    case "new": // entered, nobody has it yet
                        baseQuery = baseQuery.Where(x => x.Assign == null && x.LatestActivity != null && x.LatestActivity.Status == 1);
                        break;
                    case "assigned": // given to a seller and still in the pipeline
                        baseQuery = baseQuery.Where(x => x.Assign != null && x.LatestActivity != null && x.LatestActivity.Status >= 2 && x.LatestActivity.Status <= 8);
                        break;
                    case "missed": // first follow-up missed, or a scheduled follow-up is overdue
                        baseQuery = baseQuery.Where(x => x.Assign != null && x.LatestActivity != null && x.LatestActivity.Status >= 2 && x.LatestActivity.Status <= 7
                                                         && (x.SlaStatus == missed || x.OverdueAt != null));
                        break;
                    case "junk":
                        baseQuery = baseQuery.Where(x => x.LatestActivity != null && x.LatestActivity.Status == 10);
                        break;
                    case "all": // everything except junk
                        baseQuery = baseQuery.Where(x => x.LatestActivity == null || x.LatestActivity.Status != 10);
                        break;
                }
            }
            // 🎯 Status filter (uses preselected latest activity)
            else if (status.HasValue && !isCareExec)
            {
                if (status == LeadActivityStatus.All)
                {
                    baseQuery = baseQuery.Where(x => x.LatestActivity != null && x.LatestActivity.Status >= 2 && x.LatestActivity.Status <= 8);
                }
                else if (status.Value == LeadActivityStatus.Assign)
                {
                    // Transfer (2) is functionally equivalent to a new Assign (3) for the new owner.
                    baseQuery = baseQuery.Where(x => x.LatestActivity != null && (x.LatestActivity.Status == 3 || x.LatestActivity.Status == 2));
                }
                else
                {
                    var wanted = (int)status.Value;
                    baseQuery = baseQuery.Where(x => x.LatestActivity != null && x.LatestActivity.Status == wanted);
                }
            }

            // Missed follow-ups (the to-do list): "first" = the follow-up after assignment was missed, "schedule" = a scheduled
            // follow-up is overdue, "any" = either.
            var missedFilter = filter?.Missed?.Trim().ToLowerInvariant();
            if (missedFilter == "first") baseQuery = baseQuery.Where(x => x.SlaStatus == missed);
            else if (missedFilter == "schedule") baseQuery = baseQuery.Where(x => x.OverdueAt != null);
            else if (missedFilter == "any") baseQuery = baseQuery.Where(x => x.SlaStatus == missed || x.OverdueAt != null);
            else if (missedFilter == "nofollowup") // in the pipeline (Transfer…Token) but nothing planned
                baseQuery = baseQuery.Where(x => x.Assign != null && x.LatestActivity != null && x.LatestActivity.Status >= 2 && x.LatestActivity.Status <= 7 && !x.HasOpenFollowUp && !x.JunkPending);

            // 📊 Total count (FAST)

            // 🔍 Search: phone key suffix, name substring, or lead id
            if (!string.IsNullOrWhiteSpace(filter?.Search))
            {
                var term = filter!.Search.Trim();
                var termKey = PhoneNumberHelper.ToContainsKey(term); // "01675827778" and "+880 1675-827778" both give "1675827778"
                var onlyDigits = new string(term.Where(char.IsDigit).ToArray());
                bool looksLikePhone = termKey != null;
                bool looksLikeId = onlyDigits.Length is >= 1 and <= 7 && onlyDigits == term.Trim();

                baseQuery = baseQuery.Where(x =>
                    // Phone: stored phone (formatting such as "+880 1708-909829" removed) ends-with the search key
                    (looksLikePhone && x.Lead.ClientInformation.Phone != null && x.Lead.ClientInformation.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(termKey!))
                    || (looksLikePhone && x.Lead.ClientInformation.AlternativePhone != null && x.Lead.ClientInformation.AlternativePhone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(termKey!))
                    // Lead id
                    || (looksLikeId && x.Lead.Id == int.Parse(onlyDigits))
                    // Name
                    || x.Lead.ClientInformation.FullName.Contains(term)
                );
            }

            var totalCount = await baseQuery.CountAsync();

            // 📦 Pagination + projection
            var data = await baseQuery
                .OrderByDescending(x => x.Assign != null ? x.Assign.CreatedAt : x.Lead.CreatedAt)
                .Select(x => new LeadDto
                {
                    Id = x.Lead.Id,
                    ClientId = x.Lead.ClientId,
                    ClientRequirementId = x.Lead.ClientRequirementId,

                    ClientType = x.Lead.ClientType,
                    SourceId = x.Lead.SourceId,

                    AffiliateName = x.Lead.AffiliateName,
                    AffiliatePhone = x.Lead.AffiliatePhone,
                    Comment = x.Lead.Comment,

                    CreatedBy = x.Lead.CreatedBy,
                    UpdatedBy = x.Lead.UpdatedBy,
                    CreatedAt = x.Lead.CreatedAt,
                    UpdatedAt = x.Lead.UpdatedAt,

                    ClientInformation = new ClientInformationDto
                    {
                        Id = x.Lead.ClientInformation.Id,
                        FullName = x.Lead.ClientInformation.FullName,
                        Phone = x.Lead.ClientInformation.Phone,
                        Address = x.Lead.ClientInformation.Address,
                        OfficeAddress = x.Lead.ClientInformation.OfficeAddress,
                        Gender = x.Lead.ClientInformation.Gender,
                        Occupation = x.Lead.ClientInformation.Occupation,
                        CompanyName = x.Lead.ClientInformation.CompanyName,
                        Designation = x.Lead.ClientInformation.Designation,
                        GovtId = x.Lead.ClientInformation.GovtId,
                        PassportNo = x.Lead.ClientInformation.PassportNo,
                        Email = x.Lead.ClientInformation.Email,
                        AlternativePhone = x.Lead.ClientInformation.AlternativePhone,
                        OverseasCountry = x.Lead.ClientInformation.OverseasCountry,
                        DateOfBirth = x.Lead.ClientInformation.DateOfbirth
                    },

                    ClientRequirement = new ClientRequirementDto
                    {
                        Id = x.Lead.ClientRequirment.Id,
                        Purpose = x.Lead.ClientRequirment.Purpose,
                        ProductType = x.Lead.ClientRequirment.ProductType,
                        PropertyTypeId = x.Lead.ClientRequirment.PropertyTypeId,
                        PropertyCategory = x.Lead.ClientRequirment.PropertyType.PropertyCategory,
                        PropertyTypeName = x.Lead.ClientRequirment.PropertyType != null
                        ? $"{x.Lead.ClientRequirment.PropertyType.PropertyCategory} {x.Lead.ClientRequirment.PropertyType.Name}"
                        : null,
                        CityId = x.Lead.ClientRequirment.CityId,
                        CityName = x.Lead.ClientRequirment.City.Name,
                        AreaId = x.Lead.ClientRequirment.AreaId,
                        AreaName = x.Lead.ClientRequirment.Area.Name,
                        Zone = x.Lead.ClientRequirment.Zone,
                        MinSize = x.Lead.ClientRequirment.MinSize,
                        MaxSize = x.Lead.ClientRequirment.MaxSize,
                        MeasurementUnitId = x.Lead.ClientRequirment.MeasurementUnitId,
                        Facing = x.Lead.ClientRequirment.Facing,
                        MinBudget = x.Lead.ClientRequirment.MinBudget,
                        MaxBudget = x.Lead.ClientRequirment.MaxBudget,
                        BedRoom = x.Lead.ClientRequirment.BedRoom,
                        BathRoom = x.Lead.ClientRequirment.BathRoom,
                        Balcony = x.Lead.ClientRequirment.Balcony,
                        Parking = x.Lead.ClientRequirment.Parking,
                        ServantRoom = x.Lead.ClientRequirment.ServantRoom,
                        ServantBath = x.Lead.ClientRequirment.ServantBath,
                        TitasGas = x.Lead.ClientRequirment.TitasGas,
                        ConstructionStatus = x.Lead.ClientRequirment.ConstructionStatus,
                        IsBachelor = x.Lead.ClientRequirment.IsBachelor,
                        FamilyMember = x.Lead.ClientRequirment.FamilyMember,
                        TimeOfRent = x.Lead.ClientRequirment.TimeOfRent.ToString()
                    },

                    LatestLeadActivity = x.LatestActivity == null ? null : new LeadActivityDto
                    {
                        Id = x.LatestActivity.Id,
                        LeadId = x.LatestActivity.LeadId,
                        Status = x.LatestActivity.Status,
                        ActivityAt = x.LatestActivity.ActivityAt,
                        Remarks = x.LatestActivity.Remarks,
                        CreatedAt = x.LatestActivity.CreatedAt
                    },
                    FollowUpDueAt = x.SlaDueAt,
                    FollowUpSlaStatus = x.SlaStatus,
                    OverdueFollowUpAt = x.OverdueAt,
                    // 1 = the follow-up after assignment was missed, 2 = a scheduled follow-up is overdue, 3 = both
                    MissedKind = x.Assign == null ? 0 : (x.SlaStatus == missed ? 1 : 0) + (x.OverdueAt != null ? 2 : 0),
                    IsReadOnly = isSeller && x.Assign != null && (x.Assign.AssignTo != me || x.SlaStatus == missed || x.JunkPending),
                    ReadOnlyReason = !(isSeller && x.Assign != null) ? null
                        : x.Assign.AssignTo != me ? "transferred"
                        : x.JunkPending ? "junk_requested"
                        : x.SlaStatus == missed ? "missed" : null,
                    JunkRequested = x.JunkPending,
                    NoFollowUp = x.Assign != null && x.LatestActivity != null && x.LatestActivity.Status >= 2 && x.LatestActivity.Status <= 7 && !x.HasOpenFollowUp && !x.JunkPending,
                    LeadAssign = x.Assign == null ? null : new LeadActivityDto
                    {
                        Id = x.Assign.Id,
                        LeadId = x.Assign.LeadId,
                        Status = x.Assign.Status,
                        AssignTo = x.Assign.AssignTo,
                        ActivityAt = x.Assign.ActivityAt,
                        Remarks = x.Assign.Remarks,
                        CreatedAt = x.Assign.CreatedAt,
                        CreatedBy = x.Assign.CreatedBy
                    }
                })
                .ToListAsync();

            return data;
        }

        public async Task<LeadDto> GetLeadById(string leadId)
        {
            var query = _context.Leads
                .AsNoTracking()
                .AsQueryable().Where(l => l.Id.ToString() == leadId);

            // 📦 Projection to DTO (NO Include needed)
            var lead = await query
                .Select(p => new LeadDto
                {
                    Id = p.Id,
                    ClientId = p.ClientId,
                    ClientRequirementId = p.ClientRequirementId,

                    ClientType = p.ClientType,
                    SourceId = p.SourceId,

                    AffiliateName = p.AffiliateName,
                    AffiliatePhone = p.AffiliatePhone,
                    Comment = p.Comment,

                    CreatedBy = p.CreatedBy,
                    UpdatedBy = p.UpdatedBy,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,

                    ClientInformation = new ClientInformationDto
                    {
                        Id = p.ClientInformation.Id,
                        FullName = p.ClientInformation.FullName,
                        Phone = p.ClientInformation.Phone,
                        Address = p.ClientInformation.Address,
                        OfficeAddress = p.ClientInformation.OfficeAddress,
                        Gender = p.ClientInformation.Gender,
                        Occupation = p.ClientInformation.Occupation,
                        CompanyName = p.ClientInformation.CompanyName,
                        Designation = p.ClientInformation.Designation,
                        GovtId = p.ClientInformation.GovtId,
                        PassportNo = p.ClientInformation.PassportNo,
                        Email = p.ClientInformation.Email,
                        AlternativePhone = p.ClientInformation.AlternativePhone,
                        OverseasCountry = p.ClientInformation.OverseasCountry,
                        DateOfBirth = p.ClientInformation.DateOfbirth
                    },

                    ClientRequirement = new ClientRequirementDto
                    {
                        Id = p.ClientRequirment.Id,
                        Purpose = p.ClientRequirment.Purpose,
                        ProductType = p.ClientRequirment.ProductType,
                        PropertyTypeId = p.ClientRequirment.PropertyTypeId,
                        PropertyCategory = p.ClientRequirment.PropertyType.PropertyCategory,
                        PropertyTypeName = p.ClientRequirment.PropertyType != null
                        ? $"{p.ClientRequirment.PropertyType.PropertyCategory} {p.ClientRequirment.PropertyType.Name}"
                        : null,
                        CityId = p.ClientRequirment.CityId,
                        CityName = p.ClientRequirment.City.Name,
                        AreaId = p.ClientRequirment.AreaId,
                        AreaName = p.ClientRequirment.Area.Name,
                        Zone = p.ClientRequirment.Zone,
                        MinSize = p.ClientRequirment.MinSize,
                        MaxSize = p.ClientRequirment.MaxSize,
                        MeasurementUnitId = p.ClientRequirment.MeasurementUnitId,
                        Facing = p.ClientRequirment.Facing,
                        MinBudget = p.ClientRequirment.MinBudget,
                        MaxBudget = p.ClientRequirment.MaxBudget,
                        BedRoom = p.ClientRequirment.BedRoom,
                        BathRoom = p.ClientRequirment.BathRoom,
                        Balcony = p.ClientRequirment.Balcony,
                        Parking = p.ClientRequirment.Parking,
                        ServantRoom = p.ClientRequirment.ServantRoom,
                        ServantBath = p.ClientRequirment.ServantBath,
                        TitasGas = p.ClientRequirment.TitasGas,
                        ConstructionStatus = p.ClientRequirment.ConstructionStatus,
                        IsBachelor = p.ClientRequirment.IsBachelor,
                        FamilyMember = p.ClientRequirment.FamilyMember,
                        TimeOfRent = p.ClientRequirment.TimeOfRent.ToString()
                    },

                    LatestLeadActivity = p.leadActivities
                        .OrderByDescending(a => a.CreatedAt)
                        .Select(a => new LeadActivityDto
                        {
                            Id = a.Id,
                            LeadId = a.LeadId,
                            Status = (int)a.Status,
                            ActivityAt = a.ActivityAt,
                            Remarks = a.Remarks,
                            CreatedAt = a.CreatedAt
                        })
                        .FirstOrDefault(),

                    LeadAssign = p.leadActivities
                        .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                        .OrderByDescending(a => a.CreatedAt)
                        .Select(a => new LeadActivityDto
                        {
                            Id = a.Id,
                            LeadId = a.LeadId,
                            Status = (int)a.Status,
                            AssignTo = a.AssignTo,
                            ActivityAt = a.ActivityAt,
                            Remarks = a.Remarks,
                            CreatedAt = a.CreatedAt,
                            CreatedBy = a.CreatedBy
                        })
                        .FirstOrDefault()
                }).FirstOrDefaultAsync();

            return lead;
        }

        /// <summary>Counts per state, from the same filtered list the page shows (so the tabs always add up).</summary>
        public async Task<LeadStateCounts> GetLeadCounts(UserRole userRole, PurposeType? purpose, string? customerCareId, string? seller, LeadListFilter? filter = null)
        {
            var all = await GetLead(userRole, purpose, null, null, customerCareId, seller, new LeadListFilter { From = filter?.From, To = filter?.To, State = "all" });
            bool InPipeline(LeadDto l, int max) => l.LatestLeadActivity != null && l.LatestLeadActivity.Status >= 2 && l.LatestLeadActivity.Status <= max;
            return new LeadStateCounts
            {
                New = all.Count(l => l.LeadAssign == null && l.LatestLeadActivity?.Status == 1),
                Assigned = all.Count(l => l.LeadAssign != null && InPipeline(l, 8)),
                Missed = all.Count(l => l.LeadAssign != null && InPipeline(l, 7) && l.MissedKind > 0),
                All = all.Count,
            };
        }

        /// Same visibility rules as <see cref="GetLead"/> (data scope, sales advisor panel, business lines), for one lead.
        public async Task<bool> CanSeeLeadAsync(UserRole userRole, int leadId)
        {
            var access = await RowAccess.ForAsync(_context, userRole, AccessKeys.LeadManage, AccessKeys.PoolSalesAdvisor);
            var me = userRole.UserId;
            var q = access.ApplyPurposeToLeads(_context.Leads.AsNoTracking().Where(l => l.Id == leadId));

            if (access.IsOwn && !access.InPool)
                q = q.Where(l => l.CreatedBy == me); // customer care: leads they entered
            else if (access.IsOwn)                    // sales advisor: unassigned leads and leads ever assigned to them
                q = q.Where(l => !l.leadActivities.Any(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                                 || l.leadActivities.Any(a => a.AssignTo == me && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer)));
            else if (access.IsBranch)
            {
                var branchUsers = access.BranchUsers(_context);
                q = q.Where(l => branchUsers.Contains(l.CreatedBy)
                                 || l.leadActivities.Any(a => a.AssignTo != null && branchUsers.Contains(a.AssignTo.Value)
                                                              && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer)));
            }
            return await q.AnyAsync();
        }

        public async Task<string?> GetReadOnlyReasonAsync(int leadId, int userId)
        {
            var assign = await _context.LeadActivities.AsNoTracking()
                .Where(a => a.LeadId == leadId && a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .Select(a => (int?)a.AssignTo).FirstOrDefaultAsync();
            if (assign == null) return null;
            if (assign != userId) return "transferred";

            if (await _context.LeadJunkRequests.AnyAsync(r => r.LeadId == leadId && r.Status == ELeadJunkRequestStatus.Pending))
                return "junk_requested";

            var sla = await _context.LeadFollowUpSla.AsNoTracking()
                .Where(s => s.LeadId == leadId).OrderByDescending(s => s.AssignedAt)
                .Select(s => (int?)s.Status).FirstOrDefaultAsync();
            return sla == (int)ELeadFollowUpSlaStatus.Missed ? "missed" : null;
        }

        public class PagedResult<T>
        {
            public List<T> Items { get; }
            public int TotalCount { get; }
            public int PageNumber { get; }
            public int PageSize { get; }

            public PagedResult(List<T> items, int totalCount, int pageNumber, int pageSize)
            {
                Items = items;
                TotalCount = totalCount;
                PageNumber = pageNumber;
                PageSize = pageSize;
            }
        }
    }
}
