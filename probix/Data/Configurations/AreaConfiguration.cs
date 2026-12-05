using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Master;

namespace ProBix.Data.Configurations
{
    public class AreaConfiguration : IEntityTypeConfiguration<Area>
    {
        public void Configure(EntityTypeBuilder<Area> builder)
        {
            builder.HasData(
                new Area { Id = 1, Name = "Bashundhara", NameBn = "বসুন্ধরা", ContentKey = "area_bashundhara", ImageUrl = "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e16776af8.jpg", SerialNo = 1, CityId = 1 },
                new Area { Id = 2, Name = "Uttara", NameBn = "উত্তরা", ContentKey = "area_uttara", ImageUrl = "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e65e02c57.jpg", SerialNo = 3, CityId = 1 },
                new Area { Id = 3, Name = "Gulshan", NameBn = "গুলশান", ContentKey = "area_gulshan", ImageUrl = "https://propertyindexbd.com/property-index-back-end/public/uploads/65b8e2f012fb3.jpg", SerialNo = 2, CityId = 1 },
                new Area { Id = 4, Name = "Banani", NameBn = "বনানী", ContentKey = "area_banani", ImageUrl = "https://propertyindexbd.com/property-index-back-end/public/uploads/65b4e65e02c57.jpg", SerialNo = 4, CityId = 1 }
            );
        }
    }
}
