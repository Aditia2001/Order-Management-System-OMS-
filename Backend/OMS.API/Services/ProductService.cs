using OMS.API.DTOs.Products;
using OMS.API.Exceptions;
using OMS.API.Interfaces;
using OMS.API.Models;

namespace OMS.API.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(
        IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<List<ProductResponse>> GetAllAsync()
    {
        var products = await _productRepository.GetAllAsync();

        return products.Select(MapToResponse).ToList();
    }

    public async Task<ProductResponse> GetByIdAsync(int id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "Product not found."
            );
        }

        return MapToResponse(product);
    }

    private static ProductResponse MapToResponse(
        Product product)
    {
        return new ProductResponse
        {
            Id = product.Id,
            Code = product.Code,
            Name = product.Name,
            StockQuantity = product.StockQuantity,
            Price = product.Price
        };
    }
}