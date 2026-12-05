namespace ProBix.Model.Product.Dto
{
    public class ProductImageVideoDto
    {
        public int Id { get; set; }

        public int PropertyId { get; set; }

        public int MediaType { get; set; }

        public string Url { get; set; } = string.Empty;

        public int? Sort { get; set; }
    }
}
