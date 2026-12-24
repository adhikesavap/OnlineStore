using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Data;
using OnlineStore.Api.Errors;
using OnlineStore.Api.Models;
using OnlineStore.Api.Models.Dto;

namespace OnlineStore.Api.Services;

public class ProductService(ApplicationDbContext db)
{
    // An expression, not a method, so EF Core turns it into SQL and reads only these columns.
    private static readonly Expression<Func<Product, ProductDto>> ToDto = p => new ProductDto(
        p.Id, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl, p.CategoryId, p.Category!.Name, p.Version);

    public async Task<PagedResult<ProductDto>> SearchAsync(ProductQuery query, CancellationToken cancellationToken)
    {
        var products = db.Products.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            products = products.Where(p => p.Name.Contains(term) || p.Category!.Name.Contains(term));
        }

        if (query.CategoryId is { } categoryId)
            products = products.Where(p => p.CategoryId == categoryId);

        if (query.Ids is { Length: > 0 } ids)
            products = products.Where(p => ids.Contains(p.Id));

        var total = await products.CountAsync(cancellationToken);

        var sorted = query.Sort switch
        {
            ProductSort.PriceLowToHigh => products.OrderBy(p => p.Price),
            ProductSort.PriceHighToLow => products.OrderByDescending(p => p.Price),
            ProductSort.Newest => products.OrderByDescending(p => p.Id),
            _ => products.OrderBy(p => p.Name)
        };

        var items = await sorted
            .ThenBy(p => p.Id) // breaks ties, so a product can't show up on two pages
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductDto>(items, total, query.Page, query.PageSize);
    }

    public Task<ProductDto?> GetAsync(int id, CancellationToken cancellationToken) =>
        db.Products.Where(p => p.Id == id).Select(ToDto).SingleOrDefaultAsync(cancellationToken);

    public async Task<ProductDto> CreateAsync(SaveProductRequest request, CancellationToken cancellationToken)
    {
        var product = new Product();
        await ApplyAsync(product, request, cancellationToken);
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return (await GetAsync(product.Id, cancellationToken))!;
    }

    public async Task<ProductDto?> UpdateAsync(int id, SaveProductRequest request, CancellationToken cancellationToken)
    {
        if (request.Version is null)
            throw RuleViolationException.BadRequest("Send the product's version when you edit it.");

        var product = await db.Products.FindAsync([id], cancellationToken);
        if (product is null)
            return null;

        // EF Core puts this in the UPDATE's WHERE clause. If the row has changed since the
        // admin opened it, no row matches and we get a DbUpdateConcurrencyException.
        db.Entry(product).Property(p => p.Version).OriginalValue = request.Version;

        await ApplyAsync(product, request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken) =>
        await db.Products.Where(p => p.Id == id).ExecuteDeleteAsync(cancellationToken) == 1;

    private async Task ApplyAsync(Product product, SaveProductRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await db.Products.AnyAsync(p => p.Name == name && p.Id != product.Id, cancellationToken))
            throw RuleViolationException.Conflict($"There is already a product called {name}.");

        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken))
            throw RuleViolationException.BadRequest("Pick a category that exists.");

        product.Name = name;
        product.Description = request.Description?.Trim();
        product.Price = request.Price;
        product.Stock = request.Stock;
        product.ImageUrl = request.ImageUrl;
        product.CategoryId = request.CategoryId;
    }
}
