using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Master;

namespace ProBix.Data.Configurations
{
    public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
    {
        public void Configure(EntityTypeBuilder<Department> builder)
        {
            builder.HasData(
                new Department { Id = 1, Name = "Administration" },
                new Department { Id = 2, Name = "Sales" },
                new Department { Id = 3, Name = "Product" },
                new Department { Id = 4, Name = "Marketing" },
                new Department { Id = 5, Name = "IT" },
                new Department { Id = 6, Name = "Executive Management" }
            );
        }
    }
}
