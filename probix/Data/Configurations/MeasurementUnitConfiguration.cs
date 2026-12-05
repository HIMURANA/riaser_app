using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Master;

namespace ProBix.Data.Configurations
{
    public class MeasurementUnitConfiguration : IEntityTypeConfiguration<MeasurementUnit>
    {
        public void Configure(EntityTypeBuilder<MeasurementUnit> builder)
        {
            builder.HasData(
                new MeasurementUnit { Id = 1, Name = "Katha", ShortName = "Katha", NameBn = "কাঠা", ShortNameBn = "কাঠা", ForLand = true, IsDefault = true },
                new MeasurementUnit { Id = 2, Name = "Bigha", ShortName = "Bigha", NameBn = "বিঘা", ShortNameBn = "বিঘা" },
                new MeasurementUnit { Id = 3, Name = "Decimal", ShortName = "Dec", NameBn = "শতক", ShortNameBn = "শতক" },
                new MeasurementUnit { Id = 4, Name = "Acre", ShortName = "Acre", NameBn = "একর", ShortNameBn = "একর" },
                new MeasurementUnit { Id = 5, Name = "Hectare", ShortName = "Ha", NameBn = "হেক্টর", ShortNameBn = "হেক্টর" },
                new MeasurementUnit { Id = 6, Name = "Square Meter", ShortName = "m²", NameBn = "বর্গমিটার", ShortNameBn = "বর্গমিটার" },

                // Flat / Building Units
                new MeasurementUnit { Id = 7, Name = "Square Feet", ShortName = "sqft", NameBn = "বর্গফুট", ShortNameBn = "বর্গফুট", IsDefault = true },
                new MeasurementUnit { Id = 8, Name = "Square Meter", ShortName = "sqm", NameBn = "বর্গমিটার", ShortNameBn = "বর্গমিটার" },
                new MeasurementUnit { Id = 9, Name = "Square Yard", ShortName = "sqyd", NameBn = "বর্গগজ", ShortNameBn = "বর্গগজ" }
            );
        }
    }
}


//{

//    "source_id": 1,
//  "client_information": {
//        "full_name": "Masud Rana",
//    "occupation": "Doctor",
//    "phone": "+08801789221349"
//  },
//  "client_requirement": {
//        "purpose": 1,
//    "product_type": 1,
//    "property_type_id": 3,
//    "city_id": 1,
//    "area_id": 1,
//    "zone": "Block C",
//    "min_size": "15000",
//    "max_size": "30000",
//    "measurement_unit_id": 7
//  }
//}