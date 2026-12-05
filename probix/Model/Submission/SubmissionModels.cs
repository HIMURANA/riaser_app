using Microsoft.AspNetCore.Http;
using ProBix.Entity.Product;
using ProBix.Entity.Submission;
using System.Text.Json.Serialization;

namespace ProBix.Model.Submission
{
    /// What a public visitor may send. Everything except name + phone is optional.
    public class PublicSubmissionRequest
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("phone")] public string? Phone { get; set; }
        [JsonPropertyName("whatsapp")] public string? Whatsapp { get; set; }
        [JsonPropertyName("email")] public string? Email { get; set; }
        [JsonPropertyName("preferred_contact")] public string? PreferredContact { get; set; }

        [JsonPropertyName("purpose")] [JsonConverter(typeof(JsonStringEnumConverter))] public PurposeType? Purpose { get; set; }
        [JsonPropertyName("property_type_id")] public int? PropertyTypeId { get; set; }
        [JsonPropertyName("city_id")] public int? CityId { get; set; }
        [JsonPropertyName("area_id")] public int? AreaId { get; set; }
        [JsonPropertyName("location_text")] public string? LocationText { get; set; }
        [JsonPropertyName("address")] public string? Address { get; set; }
        [JsonPropertyName("latitude")] public decimal? Latitude { get; set; }
        [JsonPropertyName("longitude")] public decimal? Longitude { get; set; }
        [JsonPropertyName("size")] public decimal? Size { get; set; }
        [JsonPropertyName("measurement_unit_id")] public int? MeasurementUnitId { get; set; }
        [JsonPropertyName("price")] public decimal? Price { get; set; }
        [JsonPropertyName("price_negotiable")] public bool? PriceNegotiable { get; set; }
        [JsonPropertyName("bedrooms")] public int? Bedrooms { get; set; }
        [JsonPropertyName("bathrooms")] public int? Bathrooms { get; set; }
        [JsonPropertyName("balconies")] public int? Balconies { get; set; }
        [JsonPropertyName("floor")] public string? Floor { get; set; }
        [JsonPropertyName("facing")] public string? Facing { get; set; }
        [JsonPropertyName("condition")] [JsonConverter(typeof(JsonStringEnumConverter))] public ConstructionStatus? Condition { get; set; }
        [JsonPropertyName("ownership_type")] [JsonConverter(typeof(JsonStringEnumConverter))] public OwnershipType? OwnershipType { get; set; }
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("amenities")] public List<string>? Amenities { get; set; }
        [JsonPropertyName("ai_assisted")] public bool AiAssisted { get; set; }

        /// Honeypot: hidden in the form, so humans leave it empty and simple bots fill it.
        [JsonPropertyName("website")] public string? Website { get; set; }
    }

    /// multipart variant: JSON in `payload` plus up to 6 photos in `images`.
    public class PublicSubmissionForm
    {
        public string? Payload { get; set; }
        public List<IFormFile>? Images { get; set; }
    }

    public class AiParseRequest
    {
        [JsonPropertyName("text")] public string? Text { get; set; }
        /// en | bn — only used to word clarification questions.
        [JsonPropertyName("locale")] public string? Locale { get; set; }
        [JsonPropertyName("website")] public string? Website { get; set; }
    }

    public class SubmissionAssignRequest
    {
        [JsonPropertyName("user_id")] public int? UserId { get; set; }
        [JsonPropertyName("note")] public string? Note { get; set; }
    }

    public class SubmissionStatusRequest
    {
        [JsonPropertyName("status")] public ESubmissionStatus Status { get; set; }
        [JsonPropertyName("note")] public string? Note { get; set; }
        [JsonPropertyName("next_action_at")] public long? NextActionAt { get; set; }
    }

    public class SubmissionNoteRequest
    {
        [JsonPropertyName("note")] public string? Note { get; set; }
        /// True records a contact attempt (also moves New → Contacted).
        [JsonPropertyName("contacted")] public bool Contacted { get; set; }
        [JsonPropertyName("next_action_at")] public long? NextActionAt { get; set; }
    }

    public class SubmissionRejectRequest
    {
        [JsonPropertyName("reason")] public string? Reason { get; set; }
    }

    /// Staff edits while collecting missing information. Only provided (non-null) fields change.
    public class SubmissionUpdateRequest : PublicSubmissionRequest
    {
        [JsonPropertyName("priority")] public int? Priority { get; set; }
    }
}
