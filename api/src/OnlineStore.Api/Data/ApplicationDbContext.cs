using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Models;

namespace OnlineStore.Api.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();

        modelBuilder.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Clothing" },
            new Category { Id = 2, Name = "Electronics" },
            new Category { Id = 3, Name = "Footwear" },
            new Category { Id = 4, Name = "Groceries" },
            new Category { Id = 5, Name = "Mobiles" });

        modelBuilder.Entity<Product>(product =>
        {
            product.HasIndex(p => p.Name).IsUnique();
            product.HasOne(p => p.Category).WithMany().OnDelete(DeleteBehavior.Restrict);
            product.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Products_Price", "[Price] > 0");
                table.HasCheckConstraint("CK_Products_Stock", "[Stock] >= 0");
            });
        });

        modelBuilder.Entity<Order>().HasOne(o => o.User).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<OrderLine>(line =>
        {
            line.ToTable("OrderLines");
            line.HasOne(l => l.Product).WithMany().OnDelete(DeleteBehavior.SetNull);
        });
    }
}
