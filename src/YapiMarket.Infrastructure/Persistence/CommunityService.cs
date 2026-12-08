using Microsoft.EntityFrameworkCore;
using YapiMarket.Application.Catalog;
using YapiMarket.Domain.Entities;

namespace YapiMarket.Infrastructure.Persistence;

public class CommunityService(YapiMarketDbContext db) : ICommunityService
{
    public async Task<IReadOnlyList<ProductSummary>> FavoritesAsync(string userId)
    {
        var products = await db.Products.AsNoTracking()
            .Where(x => x.IsActive && x.Category.IsActive && db.Favorites.Any(f => f.UserId == userId && f.ProductId == x.Id))
            .Include(x => x.Category).Include(x => x.Images).ToListAsync();
        return products.Select(CatalogService.Map).ToList();
    }
    public Task<bool> IsFavoriteAsync(string userId, int productId) => db.Favorites.AnyAsync(x => x.UserId == userId && x.ProductId == productId);
    public async Task SetFavoriteAsync(string userId, int productId, bool saved)
    {
        if (!await db.Products.AnyAsync(x => x.Id == productId && x.IsActive)) return;
        var existing = await db.Favorites.SingleOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId);
        if (saved && existing is null) db.Favorites.Add(new Favorite { UserId = userId, ProductId = productId });
        if (!saved && existing is not null) db.Favorites.Remove(existing);
        await db.SaveChangesAsync();
    }
    public async Task<IReadOnlyList<ReviewSummary>> ReviewsAsync(int productId) => await db.Reviews.AsNoTracking().Where(x => x.ProductId == productId)
        .OrderByDescending(x => x.CreatedAtUtc).Select(x => new ReviewSummary(x.Author, x.Rating, x.Comment, x.CreatedAtUtc)).ToListAsync();
    public async Task SaveReviewAsync(string userId, int productId, int rating, string comment)
    {
        if (rating is < 1 or > 5 || string.IsNullOrWhiteSpace(comment) || comment.Trim().Length is < 3 or > 1000)
            throw new ArgumentException("Puan 1–5, yorum 3–1000 karakter olmalıdır.");
        if (!await db.Products.AnyAsync(x => x.Id == productId && x.IsActive)) throw new ArgumentException("Ürün bulunamadı.");
        var author = await db.Users.Where(x => x.Id == userId).Select(x => x.FullName).SingleAsync();
        var review = await db.Reviews.SingleOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId);
        if (review is null) { review = new ProductReview { UserId = userId, ProductId = productId }; db.Reviews.Add(review); }
        review.Author = author; review.Rating = rating; review.Comment = comment.Trim(); review.CreatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }
}
