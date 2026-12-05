using ProBix.Entity.Lead;
using ProBix.Entity.Master;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Model.Lead.Dto
{
    public class LeadDto
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public int ClientRequirementId { get; set; }

        public ClientType? ClientType { get; set; }
        public int SourceId { get; set; }

        public string? AffiliateName { get; set; }
        public string? AffiliatePhone { get; set; }
        public string? Comment { get; set; }

        public ClientInformationDto ClientInformation { get; set; } = null!;
        public ClientRequirementDto ClientRequirement { get; set; } = null!;
        public LeadActivityDto? LatestLeadActivity { get; set; }
        public LeadActivityDto? LeadAssign { get; set; }

        /// <summary>Follow-up deadline of the current assignment (Unix ms), null for leads assigned before the SLA existed.</summary>
        public long? FollowUpDueAt { get; set; }

        /// <summary>ELeadFollowUpSlaStatus of the current assignment: 0 pending, 1 followed up, 2 missed, 3 superseded.</summary>
        public int? FollowUpSlaStatus { get; set; }

        /// <summary>Date of the oldest scheduled follow-up that is still open although its time has passed.</summary>
        public long? OverdueFollowUpAt { get; set; }

        /// <summary>0 none, 1 the first follow-up after assignment was missed, 2 a scheduled follow-up is overdue, 3 both.</summary>
        public int MissedKind { get; set; }

        /// <summary>True when the signed-in sales advisor may only look at this lead (see <see cref="ReadOnlyReason"/>).</summary>
        public bool IsReadOnly { get; set; }

        /// <summary>"missed" (first follow-up missed, waiting to be reassigned), "transferred" (now belongs to someone else)
        /// or "junk_requested" (the seller asked to junk it; the call center has to decide).</summary>
        public string? ReadOnlyReason { get; set; }

        /// <summary>A junk request for this lead is waiting for the call center's decision.</summary>
        public bool JunkRequested { get; set; }

        /// <summary>Assigned and still in the pipeline (Transfer…Token), but no follow-up is planned.</summary>
        public bool NoFollowUp { get; set; }

        public int CreatedBy { get; set; }
        public int? UpdatedBy { get; set; }
        public long CreatedAt { get; set; }
        public long? UpdatedAt { get; set; }
    }

    /// <summary>Extra filters of the lead list.</summary>
    public class LeadListFilter
    {
        /// <summary>Lead created from / before these Unix milliseconds (To is exclusive).</summary>
        public long? From { get; set; }
        public long? To { get; set; }
        /// <summary>new | assigned | missed | junk | all</summary>
        public string? State { get; set; }
        /// <summary>first | schedule | any | nofollowup (in the pipeline but nothing planned)</summary>
        public string? Missed { get; set; }
        /// <summary>
        /// Free-text / phone search. When set, date filters (From/To) are ignored so old leads
        /// can be found. Digits ≥ 3 are matched as a phone-key suffix; a plain number ≤ 7 chars
        /// also matches lead id; otherwise matched as a name substring.
        /// </summary>
        public string? Search { get; set; }
    }

    public class LeadStateCounts
    {
        public int New { get; set; }
        public int Assigned { get; set; }
        public int Missed { get; set; }
        public int All { get; set; }
    }

    public class ClientInformationDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = null!;
        public string Phone { get; set; } = null!;

        public string? Address { get; set; }
        public string? OfficeAddress { get; set; }
        public string? Gender { get; set; }
        public string? Occupation { get; set; }
        public string? CompanyName { get; set; }
        public string? Designation { get; set; }

        public string? GovtId { get; set; }
        public string? PassportNo { get; set; }
        public string? Email { get; set; }
        public string? AlternativePhone { get; set; }
        public string? OverseasCountry { get; set; }
        public long? DateOfBirth { get; set; }
    }

    public class ClientRequirementDto
    {
        public int Id { get; set; }

        public PurposeType Purpose { get; set; }
        public ProductType ProductType { get; set; }

        public int PropertyTypeId { get; set; }

        public PropertyCategory PropertyCategory { get; set; }
        public string PropertyTypeName { get; set; }
        public int CityId { get; set; }
        public string CityName { get; set; }
        public int AreaId { get; set; }
        public string AreaName { get; set; }
        public string? Zone { get; set; }
        public string? MinSize { get; set; }
        public string? MaxSize { get; set; }

        public int? MeasurementUnitId { get; set; }
        public string? Facing { get; set; }

        public string? MinBudget { get; set; }
        public string? MaxBudget { get; set; }

        public string? BedRoom { get; set; }
        public string? BathRoom { get; set; }
        public string? Balcony { get; set; }
        public string? Parking { get; set; }

        public bool? ServantRoom { get; set; }
        public bool? ServantBath { get; set; }
        public bool? TitasGas { get; set; }

        public ConstructionStatus? ConstructionStatus { get; set; }
        public bool? IsBachelor { get; set; }
        public string? FamilyMember { get; set; }
        public string? TimeOfRent { get; set; }
    }

    public class LeadActivityDto
    {
        public int Id { get; set; }
        public int LeadId { get; set; }

        public int Status { get; set; }
        public long? ActivityAt { get; set; }
        public int? AssignTo { get; set; }

        public string? PriceMatch { get; set; }
        public string? OfferedPrice { get; set; }
        public int[]? ProductIds { get; set; }
        public string? TokenAmount { get; set; }
        public string? Remarks { get; set; }

        public int CreatedBy { get; set; }
        public int? UpdatedBy { get; set; }
        public long CreatedAt { get; set; }
        public long? UpdatedAt { get; set; }
    }

   public class LeadDetailsDto
    {
        public LeadDto Lead { get; set; }
        public List<LeadActivityDto>? LeadActivities { get; set; }
        public List<LeadFollowUp>? Schedules { get; set; }
        /// The call center attached a voice note when it made this lead (play it from GET api/lead/{id}/voice-note).
        public bool HasVoiceNote { get; set; }
    }

    /// <summary>One item returned by the GET api/lead/follow-ups/panel endpoint.</summary>
    public class FollowUpPanelItemDto
    {
        public int Id { get; set; }
        public int LeadId { get; set; }
        public long FollowUpDate { get; set; }
        public bool IsCompleted { get; set; }
        public string? Remarks { get; set; }
        public int FollowUpType { get; set; }
        public bool IsAutoCreated { get; set; }
        /// <summary>Business queue used by the dashboard: new, today, overdue, tomorrow or all.</summary>
        public string QueueType { get; set; } = string.Empty;
        /// <summary>True when the assignment is still waiting for the seller's first action.</summary>
        public bool IsNewLead { get; set; }
        /// <summary>True when this is a first-contact overdue SLA item.</summary>
        public bool IsSlaMissed { get; set; }
        public int CreatedBy { get; set; }
        /// <summary>Flat subset of the lead — enough for the panel card.</summary>
        public FollowUpPanelLeadDto? Lead { get; set; }
    }

    public class FollowUpPanelLeadDto
    {
        public int Id { get; set; }
        public string? ClientName { get; set; }
        public string? Phone { get; set; }
        public string? AlternativePhone { get; set; }
        public int? AssigneeId { get; set; }
        public string? AssigneeName { get; set; }
        public int? LatestStatus { get; set; }
        public string? LatestStatusLabel { get; set; }
        /// <summary>Sell / Rent / Land (PurposeType value) — the lead list is split by it, so the dashboard link needs it.</summary>
        public int? Purpose { get; set; }
    }
}

