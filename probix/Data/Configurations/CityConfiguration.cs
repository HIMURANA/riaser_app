using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Master;

namespace ProBix.Data.Configurations
{
    public class CityConfiguration : IEntityTypeConfiguration<City>
    {
        public void Configure(EntityTypeBuilder<City> builder)
        {
            builder.HasData(
                new City { Id = 1, Name = "Dhaka", NameBn = "ঢাকা", ContentKey = "city_dhaka", ImageUrl = "https://images.pexels.com/photos/34043522/pexels-photo-34043522.jpeg" }
            );
        }
    }
}
