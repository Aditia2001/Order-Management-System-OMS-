using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OMS.API.DTOs.Products;
using OMS.API.Helpers;
using OMS.API.Interfaces;

namespace OMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(
        IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await _productService.GetAllAsync();

        return Ok(
            ApiResponse<List<ProductResponse>>.Ok(
                result,
                "Products retrieved successfully."
            )
        );
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _productService.GetByIdAsync(id);

        return Ok(
            ApiResponse<ProductResponse>.Ok(
                result,
                "Product retrieved successfully."
            )
        );
    }
}