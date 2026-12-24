using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Models;

namespace OnlineStore.Api.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();

        modelBuilder.Entity<Category>().HasData(
            new Category { CategoryId = 1, CategoryName = "Clothing" },
            new Category { CategoryId = 2, CategoryName = "Electronics" },
            new Category { CategoryId = 3, CategoryName = "Footwear" },
            new Category { CategoryId = 4, CategoryName = "Groceries" },
            new Category { CategoryId = 5, CategoryName = "Mobiles" });
    }
}
