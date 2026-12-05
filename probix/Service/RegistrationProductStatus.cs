using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Product;

namespace ProBix.Service
{
    /// <summary>
    /// Keeps a product's onboarding status in step with lead registrations: a registered product becomes SoldOut
    /// (which also takes it off the public website); when its registration is moved to another product or removed,
    /// the product goes back to the status it had before. Callers save and own the transaction.
    /// </summary>
    public static class RegistrationProductStatus
    {
        private static IQueryable<ProductOnboardActivity> Latest(AppDbContext db, int productId) =>
            db.ProductOnboardActivities.Where(a => a.ProductId == productId).OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id);

        /// <summary>Adds a SoldOut activity unless the product is already SoldOut. Does not save.</summary>
        public static async Task MarkSoldOutAsync(AppDbContext db, int productId, string remarks)
        {
            var latest = await Latest(db, productId).FirstOrDefaultAsync();
            if (latest?.Status == ProductOnboardStatus.SoldOut) return;

            db.ProductOnboardActivities.Add(new ProductOnboardActivity
            {
                ProductId = productId,
                Status = ProductOnboardStatus.SoldOut,
                VisitedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                IsPublished = false,
                Remarks = remarks
            });
        }

        /// <summary>
        /// Undoes SoldOut when no registration is left for the product: re-adds the last status it had before SoldOut.
        /// Does nothing if the product is not SoldOut, still has another registration, or has no earlier status. Does not save.
        /// </summary>
        public static async Task ReleaseAsync(AppDbContext db, int productId, int ignoreRegistrationId, string remarks)
        {
            if (await db.LeadRegistrations.AnyAsync(r => r.ProductId == productId && r.Id != ignoreRegistrationId)) return;

            var latest = await Latest(db, productId).FirstOrDefaultAsync();
            if (latest?.Status != ProductOnboardStatus.SoldOut) return;

            var previous = await Latest(db, productId).Where(a => a.Status != ProductOnboardStatus.SoldOut).FirstOrDefaultAsync();
            if (previous == null) return;

            db.ProductOnboardActivities.Add(new ProductOnboardActivity
            {
                ProductId = productId,
                Status = previous.Status,
                VisitedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                IsPublished = previous.IsPublished,
                Remarks = remarks
            });
        }
    }
}
