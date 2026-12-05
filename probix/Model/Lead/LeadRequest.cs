using ProBix.Entity.Lead;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Lead
{
    public class LeadRequest
    {
        [JsonPropertyName("client_type")]
        public ClientType? ClientType { get; set; }

        [Required]
        [JsonPropertyName("source_id")]
        public int SourceId { get; set; }

        [JsonPropertyName("affiliate_name")]
        [MaxLength(500)]
        public string? AffiliateName { get; set; }

        [JsonPropertyName("affiliate_phone")]
        public string? AffiliatePhone { get; set; }

        [JsonPropertyName("comment")]
        public string? Comment { get; set; }

        // 🔹 Client Info
        [Required]
        [JsonPropertyName("client_information")]
        public ClientInformationRequest ClientInformation { get; set; } = null!;

        // 🔹 Client Requirement
        [Required]
        [JsonPropertyName("client_requirement")]
        public ClientRequirementRequest ClientRequirement { get; set; } = null!;
    }

    public class LeadUpdateRequest : LeadRequest
    {
        [Key]
        [Required]
        [JsonPropertyName("id")]
        public int Id { get; set; }

        /// <summary>KYC only: the next follow-up the seller plans (FollowUpType value, future date).</summary>
        [JsonPropertyName("next_follow_up_type")]
        public int? NextFollowUpType { get; set; }

        [JsonPropertyName("next_follow_up_date")]
        public long? NextFollowUpDate { get; set; }

        [JsonPropertyName("next_follow_up_remarks")]
        [MaxLength(500)]
        public string? NextFollowUpRemarks { get; set; }
    }
    public class ClientInformationRequest
    {
        [Required]
        [JsonPropertyName("full_name")]
        [MaxLength(200)]
        public string FullName { get; set; } = string.Empty;

        [JsonPropertyName("address")]
        [MaxLength(500)]
        public string? Address { get; set; }

        [JsonPropertyName("office_address")]
        [MaxLength(500)]
        public string? OfficeAddress { get; set; }

        [JsonPropertyName("gender")]
        [MaxLength(50)]
        public string? Gender { get; set; }

        [JsonPropertyName("occupation")]
        [MaxLength(100)]
        public string? Occupation { get; set; } = string.Empty;

        [JsonPropertyName("company_name")]
        [MaxLength(100)]
        public string? CompanyName { get; set; } = string.Empty;

        [JsonPropertyName("designation")]
        [MaxLength(100)]
        public string? Designation { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        [MaxLength(50)]
        public string? Email { get; set; }

        [Required]
        [JsonPropertyName("phone")]
        public string Phone { get; set; } = string.Empty;

        [JsonPropertyName("alternative_phone")]
        public string? AlternativePhone { get; set; }

        [JsonPropertyName("overseas_country")]
        public string? OverseasCountry { get; set; }

        [JsonPropertyName("date_of_birth")]
        public long? DateOfBirth { get; set; }
    }

    public class ClientRequirementRequest
    {
        [Required]
        [JsonPropertyName("purpose")]
        public PurposeType Purpose { get; set; }

        [Required]
        [JsonPropertyName("product_type")]
        public ProductType ProductType { get; set; }

        [Required]
        [JsonPropertyName("property_type_id")]
        public int PropertyTypeId { get; set; }

        [Required]
        [JsonPropertyName("city_id")]
        public int CityId { get; set; }

        [Required]
        [JsonPropertyName("area_id")]
        public int AreaId { get; set; }

        [JsonPropertyName("zone")]
        public string? Zone { get; set; }

        [JsonPropertyName("min_size")]
        public string? MinSize { get; set; }

        [JsonPropertyName("max_size")]
        public string? MaxSize { get; set; }

        [JsonPropertyName("measurement_unit_id")]
        public int? MeasurementUnitId { get; set; }

        [JsonPropertyName("facing")]
        public string? Facing { get; set; }

        [JsonPropertyName("min_budget")]
        public string? MinBudget { get; set; }

        [JsonPropertyName("max_budget")]
        public string? MaxBudget { get; set; }

        [JsonPropertyName("bed_room")]
        public string? BedRoom { get; set; }

        [JsonPropertyName("bath_room")]
        public string? BathRoom { get; set; }

        [JsonPropertyName("balcony")]
        public string? Balcony { get; set; }

        [JsonPropertyName("parking")]
        public string? Parking { get; set; }

        [JsonPropertyName("servant_room")]
        public bool? ServantRoom { get; set; }

        [JsonPropertyName("servant_bath")]
        public bool? ServantBath { get; set; }

        [JsonPropertyName("titas_gas")]
        public bool? TitasGas { get; set; }

        [JsonPropertyName("construction_status")]
        public ConstructionStatus? ConstructionStatus { get; set; }

        [JsonPropertyName("is_bachelor")]
        public bool? IsBachelor { get; set; }

        [JsonPropertyName("family_member")]
        public string? FamilyMember { get; set; }

        [JsonPropertyName("time_of_rent")]
        public long? TimeOfRent { get; set; }
    }

    public class LeadAssignRequest
    {
        [Required]
        [JsonPropertyName("leadIds")]
        public int[] LeadIds { get; set; } = [];

        [Required]
        [JsonPropertyName("assign_to")]
        public int AssignTo { get; set; }

        [JsonPropertyName("remarks")]
        public string? Remarks { get; set; }
    }

    public class LeadProgressRequest
    {
        [Required]
        [JsonPropertyName("lead_id")]
        public int LeadId { get; set; }

        [Required]
        [JsonPropertyName("status")]
        public LeadActivityStatus Status { get; set; }

        /// <summary>Next follow-up (required for KYC / Prospect / High Prospect / Token): FollowUpType value.</summary>
        [JsonPropertyName("next_follow_up_type")]
        public int? NextFollowUpType { get; set; }

        [JsonPropertyName("next_follow_up_date")]
        public long? NextFollowUpDate { get; set; }

        [JsonPropertyName("next_follow_up_remarks")]
        [MaxLength(500)]
        public string? NextFollowUpRemarks { get; set; }

        [JsonPropertyName("activity_at")]
        public long? ActivityAt { get; set; }

        [JsonPropertyName("price_match")]
        public int? PriceMatch { get; set; }

        [JsonPropertyName("offered_price")]
        public long? OfferedPrice { get; set; }

        [JsonPropertyName("productIds")]
        public int[]? ProductIds { get; set; } = [];

        [JsonPropertyName("token_amount")]
        public long? TokenAmount { get; set; }

        /// <summary>Registration step only: what the buyer paid at registration.</summary>
        [JsonPropertyName("registration_amount")]
        public decimal? RegistrationAmount { get; set; }

        /// <summary>Registration step only: the commission earned on this registration.</summary>
        [JsonPropertyName("commission_amount")]
        public decimal? CommissionAmount { get; set; }

        [JsonPropertyName("remarks")]
        public string? Remarks { get; set; }
    }

    /// <summary>Adds the missing registration details to a lead that was registered before they were recorded.</summary>
    public class LeadRegistrationCreateRequest : LeadRegistrationUpdateRequest
    {
        [JsonPropertyName("lead_id")]
        public int LeadId { get; set; }
    }

    public class LeadRegistrationUpdateRequest
    {
        [JsonPropertyName("product_id")]
        public int ProductId { get; set; }

        [JsonPropertyName("registration_amount")]
        public decimal RegistrationAmount { get; set; }

        [JsonPropertyName("commission_amount")]
        public decimal CommissionAmount { get; set; }

        [JsonPropertyName("registered_at")]
        public long? RegisteredAt { get; set; }

        [MaxLength(1000)]
        [JsonPropertyName("remarks")]
        public string? Remarks { get; set; }
    }
}


