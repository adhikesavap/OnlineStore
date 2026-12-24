using OnlineStore.Api.Models;
using System.Linq.Expressions;

namespace OnlineStore.Api.Repository.IRepository
{
    public interface IProductRepository : IRepository<Product>
 
    {
        Task<Product> UpdateAsync(Product entity);
    }
}