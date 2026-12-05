namespace ProBix.Model.Product.Dto
{
    public class ProductPriceDto
    {
        public int Id { get; set; }

        public int PropertyId { get; set; }

        public decimal OfferPrice { get; set; }

        public decimal BottomPrice { get; set; }

        public decimal? CommissionPercent { get; set; }

        public decimal CommissionFixed { get; set; }

        public decimal CommissionAmount { get; set; }

        public int PropertyChannel { get; set; }

        public string? CompanyName { get; set; }

        public string? ContactPerson { get; set; }

        public string? ContactPhoneNo { get; set; }

        public string? AgreementUpload { get; set; }
    }
}
