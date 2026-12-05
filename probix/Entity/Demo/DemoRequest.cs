using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Demo
{
    public enum EDemoRequestStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2,
        Revoked = 3
    }

    /// A prospect's request to try the read-only HR demo. Once approved, a random access token is
    /// issued (only its SHA-256 hash is stored) that is valid for 3 days from approval.
    [Table("demo_requests")]
    [Index(nameof(Email))]
    [Index(nameof(TokenHash))]
    public class DemoRequest : BaseEntity
    {
        [Required]
        [Column("name", TypeName = "nvarchar(200)")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Column("phone", TypeName = "varchar(50)")]
        [MaxLength(50)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [Column("email", TypeName = "varchar(200)")]
        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [Column("company", TypeName = "nvarchar(200)")]
        [MaxLength(200)]
        public string? Company { get; set; }

        [Column("status")]
        public EDemoRequestStatus Status { get; set; } = EDemoRequestStatus.Pending;

        /// SHA-256 (hex) of the access token. The raw token is shown once at approval time.
        [Column("token_hash", TypeName = "varchar(64)")]
        [MaxLength(64)]
        public string? TokenHash { get; set; }

        [Column("approved_by")]
        public int? ApprovedBy { get; set; }

        [Column("approved_at")]
        public long? ApprovedAt { get; set; }

        /// Unix milliseconds. Access (all sessions) ends here.
        [Column("expires_at")]
        public long? ExpiresAt { get; set; }

        [Column("last_access_at")]
        public long? LastAccessAt { get; set; }

        [Column("access_count")]
        public int AccessCount { get; set; }

        [Column("admin_note", TypeName = "nvarchar(500)")]
        [MaxLength(500)]
        public string? AdminNote { get; set; }
    }
}
