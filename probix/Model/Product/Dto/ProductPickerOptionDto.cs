using ProBix.Entity.Product;

namespace ProBix.Model.Product.Dto
{
    /// <summary>One row of a product dropdown: just enough to build its label, group and size. See GET api/product/options.</summary>
    public class ProductPickerOptionDto
    {
        public int Id { get; set; }
        public string? PropertyId { get; set; }
        public string? HouseNo { get; set; }
        public string? Road { get; set; }
        public string? AreaName { get; set; }
        public string? ZoneName { get; set; }
        public string? Size { get; set; }
        public string? LandSize { get; set; }
        public string? MeasurementUnitName { get; set; }
        public PurposeType Purpose { get; set; }
        public string? BranchName { get; set; }
    }
}
