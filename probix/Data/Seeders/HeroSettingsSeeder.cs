using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Website;

namespace ProBix.Data.Seeders
{
    /// Backfills the shared banner copy from Page Texts. It never replaces existing banner media or edits.
    public sealed class HeroSettingsSeeder
    {
        private readonly AppDbContext _db;
        public HeroSettingsSeeder(AppDbContext db) => _db = db;

        public async Task SeedAsync()
        {
            var creator = await _db.Users.AsNoTracking().Where(u => u.IsSuper == true).Select(u => u.Id).FirstOrDefaultAsync();
            var pages = await _db.PageMetas.AsNoTracking().Where(p => HeroSettings.Pages.Contains(p.PageKey)).ToListAsync();
            var settings = await _db.HeroSettings.Where(h => HeroSettings.Pages.Contains(h.PageKey)).ToListAsync();

            foreach (var page in HeroSettings.Pages)
            {
                var existing = settings.FirstOrDefault(h => h.PageKey == page);
                var meta = pages.FirstOrDefault(p => p.PageKey == page);
                if (existing == null)
                {
                    if (meta == null) continue;
                    existing = new HeroSettings { PageKey = page, Mode = HeroSettings.ModeSlider, CreatedBy = creator };
                    _db.HeroSettings.Add(existing);
                    settings.Add(existing);
                }

                if (string.IsNullOrWhiteSpace(existing.EyebrowEn)) existing.EyebrowEn = meta?.EyebrowEn;
                if (string.IsNullOrWhiteSpace(existing.EyebrowBn)) existing.EyebrowBn = meta?.EyebrowBn;
                if (string.IsNullOrWhiteSpace(existing.TitleEn)) existing.TitleEn = meta?.TitleEn ?? "";
                if (string.IsNullOrWhiteSpace(existing.TitleBn)) existing.TitleBn = meta?.TitleBn ?? "";
                if (string.IsNullOrWhiteSpace(existing.SubtitleEn)) existing.SubtitleEn = meta?.SubtitleEn ?? "";
                if (string.IsNullOrWhiteSpace(existing.SubtitleBn)) existing.SubtitleBn = meta?.SubtitleBn ?? "";
            }

            await _db.SaveChangesAsync();
        }
    }
}
