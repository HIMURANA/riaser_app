using ProBix.Entity.Auth;
using ProBix.Entity.Master;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Product
{

    [Table("product_price")]
    public class ProductPrice : BaseEntity
    {
        [Required]
        [Column("property_id")]
        public int PropertyId { get; set; }

        [ForeignKey("PropertyId")]
        public virtual ProductBasicInfo? Product { get; set; }

        [Required]
        [Column("offer_price")]
        public decimal OfferPrice { get; set; }

        [Required]
        [Column("bottom_price")]
        public decimal BottomPrice { get; set; }

        [Column("commission_percent")]
        public decimal? CommissionPercent { get; set; }

        [Required]
        [Column("commission_fixed")]
        public decimal CommissionFixed { get; set; }

        [Required]
        [Column("commission_amount")]
        public decimal CommissionAmount { get; set; }

        [Required]
        [Column("property_channel")]
        public PropertyChannel PropertyChannel { get; set; }  

        [Column("company_name")]
        [MaxLength(500)]
        public string? CompanyName { get; set; }

        [Column("contact_person")]
        [MaxLength(500)]
        public string? ContactPerson { get; set; }

        [Column("contact_phone_no")]
        [MaxLength(50)]
        public string? ContactPhoneNo { get; set; }

        [Column("agreement_upload")]
        public string? AgreementUpload { get; set; }
    }

    public enum PropertyChannel
    {
        InHouse = 1,
        Company = 2,
        AgentAndMedia = 3
    }
}
