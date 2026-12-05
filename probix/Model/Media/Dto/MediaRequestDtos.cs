using ProBix.Entity.Media;
using ProBix.Entity.Product;

namespace ProBix.Model.Media.Dto
{
    public class UserRefDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? EmployeeId { get; set; }
        public string? ImgUrl { get; set; }
    }

    public class MediaEditTaskDto
    {
        public int Id { get; set; }
        public int RequestId { get; set; }
        public MediaEditKind Kind { get; set; }
        public UserRefDto? Assignee { get; set; }
        public long? EstStartAt { get; set; }
        public long? EstCompleteAt { get; set; }
        public long? CompletedAt { get; set; }
        public string? OutputLink { get; set; }
        public MediaEditTaskStatus Status { get; set; }
        public string? Remarks { get; set; }
        public bool IsOverdue { get; set; }
    }

    public class MediaRequestListDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string? PiCode { get; set; }
        public string? HouseNo { get; set; }
        public string? Road { get; set; }
        public string? AreaName { get; set; }
        public string? ZoneName { get; set; }
        public PurposeType Purpose { get; set; }
        public string? PropertyTypeName { get; set; }
        public string? Size { get; set; }
        public string? SizeUnit { get; set; }
        public MediaPriority Priority { get; set; }
        public MediaShootType ShootType { get; set; }
        public MediaRequestKind Kind { get; set; }
        public MediaRequestStatus Status { get; set; }
        public long PreferredDate { get; set; }
        public long? ScheduledDate { get; set; }
        public long? ShootDoneAt { get; set; }
        public int ReshootCount { get; set; }
        public long StatusChangedAt { get; set; }
        public long CreatedAt { get; set; }
        public UserRefDto? RequestedBy { get; set; }
        public UserRefDto? Assignee { get; set; }
        public List<MediaEditTaskDto> EditTasks { get; set; } = new();
        /// Shoot date passed without "shoot done", or an edit ETA passed without "done".
        public bool IsOverdue { get; set; }
    }

    public class MediaRequestLogDto
    {
        public int Id { get; set; }
        public MediaRequestStatus? FromStatus { get; set; }
        public MediaRequestStatus ToStatus { get; set; }
        public long? OldDate { get; set; }
        public long? NewDate { get; set; }
        public string? Reason { get; set; }
        public string? Note { get; set; }
        public long CreatedAt { get; set; }
        public UserRefDto? CreatedBy { get; set; }
    }

    public class AdCampaignSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public AdCampaignStatus Status { get; set; }
        public string? MetaAdId { get; set; }
        public long? PlannedStartAt { get; set; }
        public long? PublishedAt { get; set; }
    }

    public class MediaRequestDetailDto : MediaRequestListDto
    {
        public string? PlanNote { get; set; }
        public string? Remarks { get; set; }
        public string? RawMediaLink { get; set; }
        public int? FollowUpId { get; set; }
        public List<MediaRequestLogDto> Logs { get; set; } = new();
        public List<AdCampaignSummaryDto> Campaigns { get; set; } = new();
    }

    public class MediaPropertyOptionDto
    {
        public int Id { get; set; }
        public string Label { get; set; } = string.Empty;
        public string? PiCode { get; set; }
        public PurposeType Purpose { get; set; }
        public string? AreaName { get; set; }
        public string? ZoneName { get; set; }
        public string? PropertyType { get; set; }
        public string? HouseNo { get; set; }
        public string? Road { get; set; }
        public string? Size { get; set; }
        public string? BedRoom { get; set; }
        public string? AskingPrice { get; set; }
    }

    public class MediaCalendarEventDto
    {
        /// "shoot" | "edit" | "work" (planned on the calendar, no property request)
        public string Type { get; set; } = string.Empty;
        /// pending | working | done
        public string Phase { get; set; } = "pending";
        public int? WorkId { get; set; }
        public MediaWorkKind? WorkKind { get; set; }
        public int? Quantity { get; set; }
        /// Work only, filled in when it was marked done: the property, the link of the finished file and the remark.
        public int? ProductId { get; set; }
        public string? OutputLink { get; set; }
        public string? DoneNote { get; set; }
        public string? Description { get; set; }
        public string? PiCode { get; set; }
        public string? RequestedByName { get; set; }
        public long? RequestedAt { get; set; }
        public long? PreferredDate { get; set; }
        public long? ScheduledDate { get; set; }
        public long? CompletedAt { get; set; }
        public MediaShootType? ShootType { get; set; }
        public int? AssigneeId { get; set; }
        public string? CreatedByName { get; set; }
        public long? CreatedAt { get; set; }
        public int RequestId { get; set; }
        public int? TaskId { get; set; }
        public string Title { get; set; } = string.Empty;
        public long Start { get; set; }
        public long? End { get; set; }
        public MediaRequestStatus Status { get; set; }
        public MediaPriority Priority { get; set; }
        public MediaEditKind? Kind { get; set; }
        public string? AssigneeName { get; set; }
    }

    public class MediaDashboardDto
    {
        public Dictionary<MediaRequestStatus, int> OpenByStatus { get; set; } = new();
        public int OverdueShoots { get; set; }
        public int OverdueEdits { get; set; }
        public int UrgentOpen { get; set; }
        public int CompletedLast30Days { get; set; }
        /// Average hours from request to onboard, over requests completed in the last 90 days.
        public double? AvgTurnaroundHours { get; set; }
    }
}
