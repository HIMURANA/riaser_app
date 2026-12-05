using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Product
{
    public class ProductPriceRequest
    {
        [Required]
        [JsonPropertyName("property_id")]
        public int PropertyId { get; set; }

        [Required]
        [JsonPropertyName("offer_price")]
        public decimal OfferPrice { get; set; }

        [Required]
        [JsonPropertyName("bottom_price")]
        public decimal BottomPrice { get; set; }

        [JsonPropertyName("commission_percent")]
        public decimal? CommissionPercent { get; set; }

        [Required]
        [JsonPropertyName("commission_fixed")]
        public decimal CommissionFixed { get; set; }

        [Required]
        [JsonPropertyName("commission_amount")]
        public decimal CommissionAmount { get; set; }

        [Required]
        [JsonPropertyName("property_channel")]
        public PropertyChannel PropertyChannel { get; set; }

        [JsonPropertyName("company_name")]
        [MaxLength(500)]
        public string? CompanyName { get; set; }

        [JsonPropertyName("contact_person")]
        [MaxLength(500)]
        public string? ContactPerson { get; set; }

        [JsonPropertyName("contact_phone_no")]
        [MaxLength(50)]
        public string? ContactPhoneNo { get; set; }

        [JsonPropertyName("agreement_upload")]
        public string? AgreementUpload { get; set; }
    }
}
