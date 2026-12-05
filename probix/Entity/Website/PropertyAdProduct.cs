using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("property_ads_products")]
    public class PropertyAdProduct : BaseEntity
    {
        [Column("ad_id")]
        [JsonPropertyName("ad_id")]
        public int AdId { get; set; }

        [Column("product_id")]
        [JsonPropertyName("product_id")]
        public int ProductId { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
