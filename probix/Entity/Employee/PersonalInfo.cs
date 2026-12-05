using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Employee
{
    [Table("personal_info")]
    public class PersonalInfo : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("first_name")]
        [JsonPropertyName("first_name")]
        public string? FirstName { get; set; }

        [Column("last_name")]
        [JsonPropertyName("last_name")]
        public string? LastName { get; set; }

        [Column("father_name")]
        [JsonPropertyName("father_name")]
        public string? FatherName { get; set; }

        [Column("father_phone")]
        [JsonPropertyName("father_phone")]
        public string? FatherPhone { get; set; }

        [Column("father_nid")]
        [JsonPropertyName("father_nid")]
        public string? FatherNid { get; set; }

        [Column("father_nid_attachment")]
        [JsonPropertyName("father_nid_attachment")]
        public string? FatherNidAttachment { get; set; }

        [Column("mother_name")]
        [JsonPropertyName("mother_name")]
        public string? MotherName { get; set; }

        [Column("mother_phone")]
        [JsonPropertyName("mother_phone")]
        public string? MotherPhone { get; set; }

        [Column("mother_nid")]
        [JsonPropertyName("mother_nid")]
        public string? MotherNid { get; set; }

        [Column("mother_nid_attachment")]
        [JsonPropertyName("mother_nid_attachment")]
        public string? MotherNidAttachment { get; set; }

        [Column("dob")]
        [JsonPropertyName("dob")]
        public long? Dob { get; set; }

        [Column("local_guardian_name")]
        [JsonPropertyName("local_guardian_name")]
        public string? LocalGuardianName { get; set; }

        [Column("local_guardian_phone")]
        [JsonPropertyName("local_guardian_phone")]
        public string? LocalGuardianPhone { get; set; }

        [Column("gender")]
        [JsonPropertyName("gender")]
        public EGender? Gender { get; set; }

        [Column("religion")]
        [JsonPropertyName("religion")]
        public EReligion? Religion { get; set; }

        [Column("marital_status")]
        [JsonPropertyName("marital_status")]
        public EMaritalStatus? MaritalStatus { get; set; }

        [Column("national_id")]
        [JsonPropertyName("national_id")]
        public string? NationalId { get; set; }

        [Column("primary_mobile")]
        [JsonPropertyName("primary_mobile")]
        public string? PrimaryMobile { get; set; }

        [Column("secondary_mobile")]
        [JsonPropertyName("secondary_mobile")]
        public string? SecondaryMobile { get; set; }

        [Column("nid_attachment")]
        [JsonPropertyName("nid_attachment")]
        public string? NidAttachment { get; set; }

        [Column("emergency_contact")]
        [JsonPropertyName("emergency_contact")]
        public string? EmergencyContact { get; set; }

        [Column("blood_group")]
        [JsonPropertyName("blood_group")]
        public EBloodGroup? BloodGroup { get; set; }

        [Column("present_address")]
        [JsonPropertyName("present_address")]
        public string? PresentAddress { get; set; }

        [Column("permanent_address")]
        [JsonPropertyName("permanent_address")]
        public string? PermanentAddress { get; set; }

        [Column("cv_attachment")]
        [JsonPropertyName("cv_attachment")]
        public string? CvAttachment { get; set; }

        [ForeignKey(nameof(UserId))]
        [JsonIgnore]
        public virtual User? User { get; set; }
    }
}
