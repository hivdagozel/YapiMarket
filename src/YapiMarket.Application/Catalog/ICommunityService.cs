namespace YapiMarket.Application.Catalog;

public record ReviewSummary(string Author, int Rating, string Comment, DateTime CreatedAtUtc);
public interface ICommunityService
{
    Task<IReadOnlyList<ProductSummary>> FavoritesAsync(string userId);
    Task<bool> IsFavoriteAsync(string userId, int productId);
    Task SetFavoriteAsync(string userId, int productId, bool saved);
    Task<IReadOnlyList<ReviewSummary>> ReviewsAsync(int productId);
    Task SaveReviewAsync(string userId, int productId, int rating, string comment);
}
