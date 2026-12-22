using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var products = modelBuilder.Entity<Product>();
        products.ToTable("products");
        products.HasKey(product => product.Id);
        products.Property(product => product.Id).HasMaxLength(64);
        products.Property(product => product.Name).HasMaxLength(200).IsRequired();
        products.Property(product => product.Description).HasMaxLength(2000).IsRequired();
        products.Property(product => product.Category).HasMaxLength(100).IsRequired();
        products.Property(product => product.Price).HasPrecision(10, 2).IsRequired();
        products.Property(product => product.Currency).HasMaxLength(3).IsRequired();
        products.Property(product => product.ImageUrl).HasMaxLength(2048);
        products.Property(product => product.InStock).IsRequired();
        products.HasIndex(product => product.Category);

        products.HasData(
            Product.Create("studio-headphones", "Studio Headphones",
                "Warm, balanced sound with all-day comfort and a beautifully simple silhouette.",
                "Tech", 148m, "USD", null, 18),
            Product.Create("pour-over-set", "Ceramic Pour-over Set",
                "A slow-morning essential, shaped by hand and finished in a soft stone glaze.",
                "Home", 64m, "USD", null, 12),
            Product.Create("weekender-duffel", "Weekender Duffel",
                "Room for one more adventure, in durable canvas with thoughtful pockets.",
                "Travel", 118m, "USD", null, 7),
            Product.Create("everyday-watch", "Everyday Watch",
                "A quiet, considered timepiece with a brushed steel case and soft leather strap.",
                "Accessories", 186m, "USD", null, 9),
            Product.Create("linen-throw", "Washed Linen Throw",
                "Relaxed European linen that gets softer with every slow Sunday.",
                "Home", 92m, "USD", null, 15),
            Product.Create("desk-lamp", "Arc Desk Lamp",
                "A warm pool of light for late-night ideas, with a sculptural ceramic base.",
                "Home", 132m, "USD", null, 5),
            Product.Create("trail-bottle", "Trail Bottle",
                "Lightweight, leakproof, and ready to go wherever the day takes you.",
                "Outdoors", 38m, "USD", null, 22),
            Product.Create("canvas-crossbody", "Canvas Crossbody",
                "A hands-free everyday companion in sturdy cotton canvas.",
                "Travel", 72m, "USD", null, 11));
    }
}
