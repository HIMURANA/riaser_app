using ProBix.Entity.Media;
using System.ComponentModel.DataAnnotations;

namespace ProBix.Model.Media
{
    public class MediaRequestCreateRequest
    {
        [Required] public int ProductId { get; set; }
        /// EditOnly = edit footage that was already shot (no shoot approval step).
        public MediaRequestKind Kind { get; set; } = MediaRequestKind.Shoot;
        public MediaPriority Priority { get; set; } = MediaPriority.Medium;
        public MediaShootType ShootType { get; set; } = MediaShootType.Both;
        [MaxLength(2000)] public string? PlanNote { get; set; }
        [Required] public long PreferredDate { get; set; }
        [MaxLength(1000)] public string? Remarks { get; set; }
    }

    /// Requester edits while the request is still "Requested". Null fields are left unchanged.
    public class MediaRequestUpdateRequest
    {
        public MediaPriority? Priority { get; set; }
        public MediaShootType? ShootType { get; set; }
        [MaxLength(2000)] public string? PlanNote { get; set; }
        public long? PreferredDate { get; set; }
        [MaxLength(1000)] public string? Remarks { get; set; }
    }

    public class MediaApproveRequest
    {
        [Required] public long ScheduledDate { get; set; }
        public int? AssigneeId { get; set; }
        [MaxLength(1000)] public string? Note { get; set; }
    }

    public class MediaRescheduleRequest
    {
        [Required] public long ScheduledDate { get; set; }
        [Required, MaxLength(1000)] public string Reason { get; set; } = string.Empty;
    }

    public class MediaReasonRequest
    {
        [MaxLength(1000)] public string? Reason { get; set; }
    }

    public class MediaShootDoneRequest
    {
        [Required] public long DoneDate { get; set; }
        [MaxLength(1000)] public string? RawMediaLink { get; set; }
        [MaxLength(1000)] public string? Note { get; set; }
    }

    public class MediaPiCodeRequest
    {
        [Required, MaxLength(50)] public string PiCode { get; set; } = string.Empty;
    }

    public class MediaEstimateRequest
    {
        [Required] public long EstStartAt { get; set; }
        [Required] public long EstCompleteAt { get; set; }
    }

    public class MediaEditDoneRequest
    {
        [MaxLength(1000)] public string? OutputLink { get; set; }
        [MaxLength(1000)] public string? Note { get; set; }
    }

    public class MediaRequestListQuery
    {
        public MediaRequestStatus? Status { get; set; }
        /// Comma-separated statuses, e.g. "1,2,20" for a board column set. Overrides Status.
        public string? Statuses { get; set; }
        public MediaPriority? Priority { get; set; }
        public long? From { get; set; }
        public long? To { get; set; }
        /// Only requests the caller requested, shoots, or edits.
        public bool Mine { get; set; }
        public bool IncludeClosed { get; set; }
        public string? Search { get; set; }
    }
}
