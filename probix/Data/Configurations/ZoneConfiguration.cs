using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Master;

namespace ProBix.Data.Configurations
{
    public class ZoneConfiguration : IEntityTypeConfiguration<Zone>
    {
        public void Configure(EntityTypeBuilder<Zone> builder)
        {
            builder.HasData(
                new Zone { Id = 1, Name = "Block A", NameBn = "ব্লক এ", SerialNo = 1, AreaId = 1 },
                new Zone { Id = 2, Name = "Block B", NameBn = "ব্লক বি", SerialNo = 2, AreaId = 1 },
                new Zone { Id = 3, Name = "Block C", NameBn = "ব্লক সি", SerialNo = 3, AreaId = 1 },
                new Zone { Id = 4, Name = "Block D", NameBn = "ব্লক ডি", SerialNo = 4, AreaId = 1 },
                new Zone { Id = 5, Name = "Block E", NameBn = "ব্লক ই", SerialNo = 5, AreaId = 1 },
                new Zone { Id = 6, Name = "Block F", NameBn = "ব্লক এফ", SerialNo = 6, AreaId = 1 },
                new Zone { Id = 7, Name = "Block G", NameBn = "ব্লক জি", SerialNo = 7, AreaId = 1 },
                new Zone { Id = 8, Name = "Block H", NameBn = "ব্লক এইচ", SerialNo = 8, AreaId = 1 },
                new Zone { Id = 9, Name = "Block I", NameBn = "ব্লক আই", SerialNo = 9, AreaId = 1 },
                new Zone { Id = 10, Name = "Block J", NameBn = "ব্লক জে", SerialNo = 10, AreaId = 1 },
                new Zone { Id = 11, Name = "Block K", NameBn = "ব্লক কে", SerialNo = 11, AreaId = 1 },
                new Zone { Id = 12, Name = "Block L", NameBn = "ব্লক এল", SerialNo = 12, AreaId = 1 },
                new Zone { Id = 13, Name = "Block M", NameBn = "ব্লক এম", SerialNo = 13, AreaId = 1 },
                new Zone { Id = 14, Name = "Block N", NameBn = "ব্লক এন", SerialNo = 14, AreaId = 1 },
                new Zone { Id = 15, Name = "Block O", NameBn = "ব্লক ও", SerialNo = 15, AreaId = 1 },
                new Zone { Id = 16, Name = "Block P", NameBn = "ব্লক পি", SerialNo = 16, AreaId = 1 },

                new Zone { Id = 17, Name = "Sector 1", NameBn = "সেক্টর ১", SerialNo = 1, AreaId = 2 },
                new Zone { Id = 18, Name = "Sector 2", NameBn = "সেক্টর ২", SerialNo = 2, AreaId = 2 },
                new Zone { Id = 19, Name = "Sector 3", NameBn = "সেক্টর ৩", SerialNo = 3, AreaId = 2 },
                new Zone { Id = 20, Name = "Sector 4", NameBn = "সেক্টর ৪", SerialNo = 4, AreaId = 2 },
                new Zone { Id = 21, Name = "Sector 5", NameBn = "সেক্টর ৫", SerialNo = 5, AreaId = 2 },
                new Zone { Id = 22, Name = "Sector 6", NameBn = "সেক্টর ৬", SerialNo = 6, AreaId = 2 },
                new Zone { Id = 23, Name = "Sector 7", NameBn = "সেক্টর ৭", SerialNo = 7, AreaId = 2 },
                new Zone { Id = 25, Name = "Sector 9", NameBn = "সেক্টর ৯", SerialNo = 9, AreaId = 2 },
                new Zone { Id = 26, Name = "Sector 10", NameBn = "সেক্টর ১০", SerialNo = 10, AreaId = 2 },
                new Zone { Id = 27, Name = "Sector 11", NameBn = "সেক্টর ১১", SerialNo = 11, AreaId = 2 },
                new Zone { Id = 28, Name = "Sector 12", NameBn = "সেক্টর ১২", SerialNo = 12, AreaId = 2 },
                new Zone { Id = 29, Name = "Sector 13", NameBn = "সেক্টর ১৩", SerialNo = 13, AreaId = 2 },
                new Zone { Id = 30, Name = "Sector 14", NameBn = "সেক্টর ১৪", SerialNo = 14, AreaId = 2 },
                new Zone { Id = 31, Name = "Sector 16", NameBn = "সেক্টর ১৫", SerialNo = 15, AreaId = 2 },
                new Zone { Id = 32, Name = "Sector 15", NameBn = "সেক্টর ১৬", SerialNo = 16, AreaId = 2 },

                new Zone { Id = 33, Name = "Gulsan 1", NameBn = "গুলশান ১", SerialNo = 1, AreaId = 3 },
                new Zone { Id = 34, Name = "Gulsan 2", NameBn = "গুলশান ২", SerialNo = 2, AreaId = 3 },
                new Zone { Id = 35, Name = "North Gulsan", NameBn = "নর্থ গুলশান", SerialNo = 3, AreaId = 3 },

                new Zone { Id = 36, Name = "Block A", NameBn = "ব্লক এ", SerialNo = 1, AreaId = 4 },
                new Zone { Id = 37, Name = "Block B", NameBn = "ব্লক বি", SerialNo = 2, AreaId = 4 },
                new Zone { Id = 38, Name = "Block C", NameBn = "ব্লক সি", SerialNo = 3, AreaId = 4 },
                new Zone { Id = 39, Name = "Block D", NameBn = "ব্লক ডি", SerialNo = 4, AreaId = 4 },
                new Zone { Id = 40, Name = "Block E", NameBn = "ব্লক ই", SerialNo = 5, AreaId = 4 },
                new Zone { Id = 41, Name = "Block F", NameBn = "ব্লক এফ", SerialNo = 6, AreaId = 4 },
                new Zone { Id = 42, Name = "Block G", NameBn = "ব্লক জি", SerialNo = 7, AreaId = 4 },
                new Zone { Id = 43, Name = "Block H", NameBn = "ব্লক এইচ", SerialNo = 8, AreaId = 4 },
                new Zone { Id = 44, Name = "Block I", NameBn = "ব্লক আই", SerialNo = 9, AreaId = 4 },
                new Zone { Id = 45, Name = "Block J", NameBn = "ব্লক জে", SerialNo = 10, AreaId = 4 },
                new Zone { Id = 46, Name = "Block K", NameBn = "ব্লক কে", SerialNo = 11, AreaId = 4 },
                new Zone { Id = 47, Name = "Block L", NameBn = "ব্লক এল", SerialNo = 12, AreaId = 4 },

                new Zone { Id = 48, Name = "Block I Extention", NameBn = "ব্লক আই এক্সটেনশন", SerialNo = 17, AreaId = 1 },
                new Zone { Id = 49, Name = "Block N Extention", NameBn = "ব্লক এন এক্সটেনশন", SerialNo = 18, AreaId = 1 },
                new Zone { Id = 50, Name = "Block P Extention", NameBn = "ব্লক পি এক্সটেনশন", SerialNo = 19, AreaId = 1 },

                new Zone { Id = 51, Name = "Sector 17", NameBn = "সেক্টর ১৭", SerialNo = 17, AreaId = 2 },
                new Zone { Id = 52, Name = "Sector 18", NameBn = "সেক্টর ১৮", SerialNo = 18, AreaId = 2 }
            );
        }
    }
}
