using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Auth;

namespace ProBix.Data.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.HasData(
                new Role { Id = 1, Name = "Super Admin", AccessLevel = 100 },

                new Role { Id = 2, Name = "Managing Director", AccessLevel = 100, DepartmentId = 1 },
                new Role { Id = 3, Name = "Head of Operation", AccessLevel = 100, DepartmentId = 1 },

                new Role { Id = 4, Name = "Sales Advisor", AccessLevel = 1, DepartmentId = 2 },
                new Role { Id = 5, Name = "Sales Manager", AccessLevel = 2, DepartmentId = 2 },
                new Role { Id = 6, Name = "Head of Sales", AccessLevel = 3, DepartmentId = 2 },

                new Role { Id = 7, Name = "Data Collector", AccessLevel = 1, DepartmentId = 3 },
                new Role { Id = 8, Name = "Product Advisor", AccessLevel = 2, DepartmentId = 3 },
                new Role { Id = 9, Name = "Product Manager", AccessLevel = 3, DepartmentId = 3 },
                new Role { Id = 10, Name = "Head of Product", AccessLevel = 4, DepartmentId = 3 },

                new Role { Id = 11, Name = "QC Supervisor", AccessLevel = 4, DepartmentId = 4 },
                new Role { Id = 12, Name = "Customer Care Executive", AccessLevel = 1, DepartmentId = 4 },
                new Role { Id = 13, Name = "Marketing Executive", AccessLevel = 2, DepartmentId = 4 },
                new Role { Id = 14, Name = "Marketing Manager", AccessLevel = 3, DepartmentId = 4 }, 

                new Role { Id = 16, Name = "Senior Creative Designer", AccessLevel = 0, DepartmentId = 4 }, 
                new Role { Id = 17, Name = "Visual Designer", AccessLevel = 0, DepartmentId = 4 }, 
                new Role { Id = 18, Name = "Content Writter", AccessLevel = 0, DepartmentId = 4 }, 
                new Role { Id = 19, Name = "SEO Expert", AccessLevel = 0, DepartmentId = 4 }, 
                new Role { Id = 20, Name = "Marketing & Communication", AccessLevel = 0, DepartmentId = 4 }, 

                new Role { Id = 21, Name = "HR Executive", AccessLevel = 1, DepartmentId = 6 },
                new Role { Id = 22, Name = "Admin", AccessLevel = 0, DepartmentId = 6 },
                new Role { Id = 23, Name = "Accounts", AccessLevel = 1, DepartmentId = 6 },
                new Role { Id = 24, Name = "Advocate", AccessLevel = 0, DepartmentId = 6 },
                new Role { Id = 25, Name = "Support Staff", AccessLevel = 0, DepartmentId = 6 },

                new Role { Id = 30, Name = "Software Developer", AccessLevel = 0, DepartmentId = 5 },

                new Role { Id = 31, Name = "Product & Sales", AccessLevel = 1, DepartmentId = 2 }
            );
        }
    }

    public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
    {
        public void Configure(EntityTypeBuilder<UserRole> builder)
        {
            builder.HasData(
                new UserRole { Id = 1, UserId = 1, RoleId = 1, }
            );
        }
    }
}
