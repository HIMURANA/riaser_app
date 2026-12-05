 using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Master;
using ProBix.Entity.Product;

namespace ProBix.Data.Configurations
{
    public class PropertyTypeConfiguration : IEntityTypeConfiguration<PropertyType>
    {
        public void Configure(EntityTypeBuilder<PropertyType> builder)
        {
            builder.HasData(
                new PropertyType { Id = 1, Name = "Land", IsLand = true, PropertyCategory= PropertyCategory.Residential},
                new PropertyType { Id = 2, Name = "Land", IsLand = true, PropertyCategory= PropertyCategory.Commercial},

                new PropertyType { Id = 3, Name = "Flat", IsLand = false, PropertyCategory= PropertyCategory.Residential},
                new PropertyType { Id = 4, Name = "Flat", IsLand = false, PropertyCategory= PropertyCategory.Commercial},

                new PropertyType { Id = 5, Name = "Building", IsLand = false, PropertyCategory = PropertyCategory.Residential },
                new PropertyType { Id = 6, Name = "Building", IsLand = false, PropertyCategory = PropertyCategory.Commercial },

                //new PropertyType { Id = 7, Name = "Room", IsLand = false, PropertyCategory = PropertyCategory.Commercial },
                new PropertyType { Id = 8, Name = "Room", IsLand = false, PropertyCategory = PropertyCategory.Residential },

                //new PropertyType { Id = 9, Name = "Penthouse", IsLand = false, PropertyCategory = PropertyCategory.Commercial },
                new PropertyType { Id = 10, Name = "Penthouse", IsLand = false, PropertyCategory = PropertyCategory.Residential },

                new PropertyType { Id = 11, Name = "Duplex", IsLand = false, PropertyCategory = PropertyCategory.Residential },
                new PropertyType { Id = 12, Name = "Duplex", IsLand = false, PropertyCategory = PropertyCategory.Commercial },

                new PropertyType { Id = 13, Name = "Triplex", IsLand = false, PropertyCategory = PropertyCategory.Residential },
                new PropertyType { Id = 14, Name = "Triplex", IsLand = false, PropertyCategory = PropertyCategory.Commercial },
                
                new PropertyType { Id = 15, Name = "Plazas", IsLand = false, PropertyCategory = PropertyCategory.Residential },
                new PropertyType { Id = 16, Name = "Plazas", IsLand = false, PropertyCategory = PropertyCategory.Commercial },

                new PropertyType { Id = 17, Name = "Space", IsLand = false, PropertyCategory = PropertyCategory.Commercial },
                new PropertyType { Id = 18, Name = "Office", IsLand = false, PropertyCategory = PropertyCategory.Commercial },
                new PropertyType { Id = 19, Name = "Warehouse", IsLand = false, PropertyCategory = PropertyCategory.Commercial },
                new PropertyType { Id = 20, Name = "Factory", IsLand = false, PropertyCategory = PropertyCategory.Commercial }
            );
        }
    }
}