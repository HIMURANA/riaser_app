using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Auth;

namespace ProBix.Data.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.HasData(
                new User { Id = 1, Name = "Super Admin", Phone = "01911562317", Email = "pi.probix@gmail.com", Password = "1234@", IsSuper = true }
            );
        }
    }
}
