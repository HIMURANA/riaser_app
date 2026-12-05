using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Master;
using ProBix.Entity.Product;

namespace ProBix.Data.Configurations
{
    public class DeveloperCompanyNameConfiguration : IEntityTypeConfiguration<DeveloperCompany>
    {
        public void Configure(EntityTypeBuilder<DeveloperCompany> builder)
        {
            builder.HasData(
               new DeveloperCompany { Id = 1, Name = "JBS HOLDINGS LIMITED", NameBn = "জেবিএস হোল্ডিংস লিমিটেড", SerialNo = 1 },
               new DeveloperCompany { Id = 2, Name = "JCX Developments Ltd.", NameBn = "জেসিএক্স ডেভেলপমেন্টস লিমিটেড", SerialNo = 2 },
               new DeveloperCompany { Id = 3, Name = "JAPASTY COMPANY LTD.", NameBn = "জাপাসটি কোম্পানি লিমিটেড", SerialNo = 3 },
               new DeveloperCompany { Id = 4, Name = "Doyel Development Properties Ltd", NameBn = "দোয়েল ডেভেলপমেন্ট প্রপার্টিজ লিমিটেড", SerialNo = 4 },
               new DeveloperCompany { Id = 5, Name = "Asset Developments & Holdings Ltd", NameBn = "অ্যাসেট ডেভেলপমেন্টস অ্যান্ড হোল্ডিংস লিমিটেড", SerialNo = 5 },
               new DeveloperCompany { Id = 6, Name = "The Structural Engineers Limited", NameBn = "দ্য স্ট্রাকচারাল ইঞ্জিনিয়ার্স লিমিটেড", SerialNo = 6 },
               new DeveloperCompany { Id = 7, Name = "Basic Builders Limited", NameBn = "বেসিক বিল্ডার্স লিমিটেড", SerialNo = 7 },
               new DeveloperCompany { Id = 8, Name = "Mybd Developments", NameBn = "মাইবিডি ডেভেলপমেন্টস", SerialNo = 8 },
               new DeveloperCompany { Id = 9, Name = "Sheltech (Pvt.) Ltd.", NameBn = "শেলটেক (প্রাঃ) লিমিটেড", SerialNo = 9 },
               new DeveloperCompany { Id = 10, Name = "Building technology & ideas ltd - bti", NameBn = "বিল্ডিং টেকনোলজি এন্ড আইডিয়াস লিমিটেড - বিটিআই", SerialNo = 10 },
               new DeveloperCompany { Id = 11, Name = "Shanta Holdings", NameBn = "শান্তা হোল্ডিংস", SerialNo = 11 },
               new DeveloperCompany { Id = 12, Name = "Reliance Holdings Ltd.", NameBn = "রিলায়েন্স হোল্ডিংস লিমিটেড", SerialNo = 12 }
           );
        }
    }
}