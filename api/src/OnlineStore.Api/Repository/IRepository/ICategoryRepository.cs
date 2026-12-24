using OnlineStore.Api.Models;

namespace OnlineStore.Api.Repository.IRepository
{
    public interface ICategoryRepository : IRepository<Category>

    {
        Task<Category> UpdateAsync(Category entity);
    }
}
