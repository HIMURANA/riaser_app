using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using System.Xml.Linq;

namespace ProBix.Entity.Auth
{
    [Table("user_otp")]
    [Index(nameof(Phone), IsUnique = true)]
    public class UserOtp
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [Column("phone", TypeName = "varchar(100)")]
        [MaxLength(100)]
        public string? Phone { get; set; }

        [Required]
        [Column("otp")]
        [Range(10000, 99999, ErrorMessage = "OTP must be between 10000 and 99999.")]
        public int Otp { get; set; }

        [Required]
        [Column("expiry_time")]
        public long ExpiryTime { get; set; }
    }
}
