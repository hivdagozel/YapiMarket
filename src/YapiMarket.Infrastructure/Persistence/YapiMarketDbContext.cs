using Microsoft.EntityFrameworkCore;
using YapiMarket.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using YapiMarket.Infrastructure.Identity;
using MassTransit;
using YapiMarket.Infrastructure.Orders;

namespace YapiMarket.Infrastructure.Persistence;

public class YapiMarketDbContext(DbContextOptions<YapiMarketDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<CatalogRevision> CatalogRevisions => Set<CatalogRevision>();
    public DbSet<UserNotification> Notifications => Set<UserNotification>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<ProductReview> Reviews => Set<ProductReview>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<OrderState> OrderStates => Set<OrderState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<ApplicationUser>().Property(x => x.FullName).HasMaxLength(100).IsRequired();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(YapiMarketDbContext).Assembly);
        modelBuilder.Entity<Product>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.Entity<CatalogRevision>().HasData(new CatalogRevision { Id = 1, Version = 1 });
        var order = modelBuilder.Entity<Order>();
        order.Property(x => x.RowVersion).IsRowVersion();
        order.Property(x => x.UserId).HasMaxLength(450);
        order.HasIndex(x => new { x.UserId, x.RequestId }).IsUnique();
        order.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        order.Property(x => x.RecipientName).HasMaxLength(100);
        order.Property(x => x.PhoneNumber).HasMaxLength(11);
        order.Property(x => x.DeliveryAddress).HasMaxLength(800);
        order.Property(x => x.CouponCode).HasMaxLength(30);
        order.Property(x => x.FailureReason).HasMaxLength(500);
        foreach (var property in new[] { nameof(Order.Subtotal), nameof(Order.Discount), nameof(Order.Total) })
            order.Property<decimal>(property).HasPrecision(18, 2);
        var item = modelBuilder.Entity<OrderItem>();
        item.HasOne(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId);
        item.Property(x => x.ProductName).HasMaxLength(200);
        item.Property(x => x.ColorName).HasMaxLength(100);
        item.Property(x => x.ColorCode).HasMaxLength(60);
        item.Property(x => x.Unit).HasMaxLength(20);
        item.Property(x => x.UnitPrice).HasPrecision(18, 2);
        item.Property(x => x.Total).HasPrecision(18, 2);
        item.Property(x => x.Quantity).HasPrecision(18, 3);
        modelBuilder.Entity<Favorite>().HasKey(x => new { x.UserId, x.ProductId });
        modelBuilder.Entity<Favorite>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        modelBuilder.Entity<Favorite>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        modelBuilder.Entity<ProductReview>().HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
        modelBuilder.Entity<ProductReview>().Property(x => x.UserId).HasMaxLength(450);
        modelBuilder.Entity<ProductReview>().Property(x => x.Author).HasMaxLength(100);
        modelBuilder.Entity<ProductReview>().Property(x => x.Comment).HasMaxLength(1000);
        modelBuilder.Entity<ProductReview>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId);
        modelBuilder.Entity<ProductReview>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        modelBuilder.Entity<ProductReview>().ToTable("Reviews", t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
        modelBuilder.Entity<Coupon>().HasKey(x => x.Code);
        modelBuilder.Entity<Coupon>().Property(x => x.Code).HasMaxLength(30);
        modelBuilder.Entity<UserNotification>().Property(x => x.UserId).HasMaxLength(450);
        modelBuilder.Entity<UserNotification>().Property(x => x.Message).HasMaxLength(500);
        modelBuilder.Entity<OrderState>().HasKey(x => x.CorrelationId);
        modelBuilder.Entity<OrderState>().Property(x => x.CurrentState).HasMaxLength(64);
        modelBuilder.Entity<OrderState>().Property(x => x.RowVersion).IsRowVersion();
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
