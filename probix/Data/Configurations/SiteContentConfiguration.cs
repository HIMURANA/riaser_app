using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Website;

namespace ProBix.Data.Configurations
{
    public class SiteSectionConfiguration : IEntityTypeConfiguration<SiteSection>
    {
        public void Configure(EntityTypeBuilder<SiteSection> b) => b.HasIndex(x => new { x.PageKey, x.SectionKey }).IsUnique();
    }

    public class SiteBlockConfiguration : IEntityTypeConfiguration<SiteBlock>
    {
        public void Configure(EntityTypeBuilder<SiteBlock> b) => b.HasIndex(x => new { x.PageKey, x.SectionKey, x.SerialNo });
    }

    public class PropertyTagConfiguration : IEntityTypeConfiguration<PropertyTag>
    {
        public void Configure(EntityTypeBuilder<PropertyTag> b) => b.HasIndex(x => new { x.Tag, x.PropertyId });
    }
}

namespace ProBix.Data.Configurations
{
    public class PageMetaConfiguration : Microsoft.EntityFrameworkCore.IEntityTypeConfiguration<ProBix.Entity.Website.PageMeta>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<ProBix.Entity.Website.PageMeta> b) => b.HasIndex(x => x.PageKey).IsUnique();
    }

    public class NavItemConfiguration : Microsoft.EntityFrameworkCore.IEntityTypeConfiguration<ProBix.Entity.Website.NavItem>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<ProBix.Entity.Website.NavItem> b) => b.HasIndex(x => new { x.Location, x.ParentId, x.SerialNo });
    }
}

namespace ProBix.Data.Configurations
{
    public class TextOverrideConfiguration : Microsoft.EntityFrameworkCore.IEntityTypeConfiguration<ProBix.Entity.Website.TextOverride>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<ProBix.Entity.Website.TextOverride> b) => b.HasIndex(x => new { x.Namespace, x.TextKey }).IsUnique();
    }
}
