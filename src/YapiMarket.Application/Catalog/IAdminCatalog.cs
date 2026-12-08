using System.ComponentModel.DataAnnotations;
using YapiMarket.Domain.Entities;
using YapiMarket.Domain.Enums;

namespace YapiMarket.Application.Catalog;

public class ProductEditor
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string Sku { get; set; } = "";
    [Required, StringLength(200)] public string Name { get; set; } = "";
    [StringLength(100)] public string Brand { get; set; } = "";
    [StringLength(4000)] public string Description { get; set; } = "";
    [Range(typeof(decimal), "0.01", "10000000", ParseLimitsInInvariantCulture = true)] public decimal Price { get; set; }
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true)] public decimal StockQuantity { get; set; }
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true)] public decimal LowStockThreshold { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    [EnumDataType(typeof(ProductUnit))] public ProductUnit Unit { get; set; } = ProductUnit.Piece;
    public bool IsActive { get; set; } = true;
}
public class CategoryEditor
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(1000)] public string Description { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
public record AdminDashboard(int TodayOrders, decimal TodayRevenue, IReadOnlyList<Product> LowStock, IReadOnlyList<Order> Orders);
public interface IAdminCatalog
{
    Task<AdminDashboard> DashboardAsync();
    Task<IReadOnlyList<Product>> ProductsAsync();
    Task<IReadOnlyList<Category>> CategoriesAsync();
    Task<Product?> ProductAsync(int id);
    Task<Category?> CategoryAsync(int id);
    Task<string?> SaveProductAsync(ProductEditor input);
    Task<string?> SaveCategoryAsync(CategoryEditor input);
    Task<string?> DeleteProductAsync(int id);
    Task<string?> DeleteCategoryAsync(int id);
    Task AddImageAsync(int id, string path);
    Task<IReadOnlyList<Order>> OrdersAsync();
    Task<Order?> OrderAsync(Guid id);
}
