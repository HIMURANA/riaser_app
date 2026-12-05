using Microsoft.EntityFrameworkCore;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Auth
{
    [Table("users")]
    [Index(nameof(Phone), IsUnique = true)]
    [Index(nameof(Email), IsUnique = true)]
    public class User : BaseEntity
    {
        [Required]
        [Column("name", TypeName = "nvarchar(500)")]
        [MaxLength(500)]
        public string? Name { get; set; }

        [Required]
        [Column("phone", TypeName = "varchar(100)")]
        [MaxLength(100)]
        public string? Phone { get; set; }

        [Column("employee_id")]
        [MaxLength(100)]
        public string? EmployeeId { get; set; }

        [Column("img_url")]
        public string? ImgUrl { get; set; }

        [Required]
        [Column("email", TypeName = "varchar(100)")]
        [MaxLength(100)]
        public string? Email { get; set; }

        [Column("password")]
        public string? Password { get; set; }

        [Column("is_super")]
        [DefaultValue(false)]
        public bool? IsSuper { get; set; }


        [Column("is_active")]
        [DefaultValue(true)]
        public bool? IsActive { get; set; }

        /// Set when an employee's resignation is approved (see Resignation). Payroll uses this,
        /// not IsActive alone, to decide whether a now-deactivated employee is still owed a payslip
        /// for a given month — they're eligible through the calendar month containing this date, and
        /// never after, even if HR generates that final payroll run after already deactivating them.
        [Column("last_working_date")]
        public long? LastWorkingDate { get; set; }

        [Column("dob")]
        public long? Dob { get; set; }

        [Column("joining_date")]
        public long? JoiningDate { get; set; }

        [Column("alternative_phone")]
        [MaxLength(100)]
        public string? AlternativePhone { get; set; }

        [Column("address")]
        public string? Address { get; set; }

        [Column("is_profile_verified")]
        [DefaultValue(false)]
        public bool IsProfileVerified { get; set; } = false;

        [Column("profile_verified_by")]
        public int? ProfileVerifiedBy { get; set; }

        [Column("profile_verified_at")]
        public long? ProfileVerifiedAt { get; set; }
    }
}
