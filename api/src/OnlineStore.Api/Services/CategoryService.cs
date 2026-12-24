using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Data;
using OnlineStore.Api.Errors;
using OnlineStore.Api.Models;
using OnlineStore.Api.Models.Dto;

namespace OnlineStore.Api.Services;

public class CategoryService(ApplicationDbContext db)
{
    public Task<List<CategoryDto>> ListAsync(CancellationToken cancellationToken) =>
        db.Categories.OrderBy(c => c.Name).Select(c => new CategoryDto(c.Id, c.Name)).ToListAsync(cancellationToken);

    public async Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = new Category { Name = request.Name.Trim() };
        await RequireUniqueNameAsync(category, cancellationToken);
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return new CategoryDto(category.Id, category.Name);
    }

    public async Task<CategoryDto?> RenameAsync(int id, SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FindAsync([id], cancellationToken);
        if (category is null)
            return null;

        category.Name = request.Name.Trim();
        await RequireUniqueNameAsync(category, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return new CategoryDto(category.Id, category.Name);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        if (await db.Products.AnyAsync(p => p.CategoryId == id, cancellationToken))
            throw RuleViolationException.Conflict("This category still has products. Move or delete them first.");

        return await db.Categories.Where(c => c.Id == id).ExecuteDeleteAsync(cancellationToken) == 1;
    }

    private async Task RequireUniqueNameAsync(Category category, CancellationToken cancellationToken)
    {
        if (await db.Categories.AnyAsync(c => c.Name == category.Name && c.Id != category.Id, cancellationToken))
            throw RuleViolationException.Conflict($"There is already a category called {category.Name}.");
    }
}
