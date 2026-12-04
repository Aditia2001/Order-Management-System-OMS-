using OMS.API.DTOs.Products;

namespace OMS.API.Interfaces;

public interface IProductService
{
    Task<List<ProductResponse>> GetAllAsync();

    Task<ProductResponse> GetByIdAsync(int id);
}