namespace ProBix.Model.Product.Dto
{
    public class ProductDetailsDto
    {
        public int PropertyId { get; set; }

        // --- Price Information ---
        public ProductPriceDto? Price { get; set; }

        // --- Features & Amenities ---
        public ProductFeatureDto? Features { get; set; }

        // --- Images & Videos ---
        public List<ProductImageVideoDto> MediaFiles { get; set; } = new();
    }
}
