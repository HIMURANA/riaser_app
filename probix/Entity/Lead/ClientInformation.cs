using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Lead
{
    [Table("client_information")]
    [Index(nameof(Phone), IsUnique = true)]
    public class ClientInformation : BaseEntity
    {
        [Required]
        [Column("full_name")]
        [MaxLength(200)]
        public string FullName { get; set; } = string.Empty;

        [Column("address")]
        [MaxLength(500)]
        public string? Address { get; set; } = string.Empty;

        [Column("office_address")]
        [MaxLength(500)]
        public string? OfficeAddress { get; set; } = string.Empty;

        [Column("gender")]
        [MaxLength(50)]
        public string? Gender { get; set; } = string.Empty;

        [Column("occupation")]
        [MaxLength(100)]
        public string? Occupation { get; set; } = string.Empty;

        [Column("company_name")]
        [MaxLength(100)]
        public string? CompanyName { get; set; } = string.Empty;

        [Column("designation")]
        [MaxLength(100)]
        public string? Designation { get; set; } = string.Empty;

        [Column("govt_id")]
        public string? GovtId { get; set; }

        [Column("passport_no")]
        public string? PassportNo { get; set; }

        [Column("email")]
        [MaxLength(50)]
        public string? Email { get; set; }

        [Required]
        [Column("phone")]
        [Length(11, 50)]
        public string? Phone { get; set; }

        [Column("alternative_phone")]
        [Length(11, 50)]
        public string? AlternativePhone { get; set; }

        [Column("overseas_country")]
        [MaxLength(100)]
        public string? OverseasCountry { get; set; }

        [Column("date_of_birth")]
        public long? DateOfbirth { set; get; }
    }
}
