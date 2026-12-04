using OMS.API.Models;

namespace OMS.API.Interfaces;

public interface IProductRepository
{
    Task<List<Product>> GetAllAsync();

    Task<Product?> GetByIdAsync(int id);

    Task<bool> DeductStockAsync(int id, int quantity);

    Task<bool> RestoreStockAsync(int id, int quantity);
}