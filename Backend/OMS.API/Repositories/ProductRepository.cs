using Microsoft.EntityFrameworkCore;
using OMS.API.Data;
using OMS.API.Interfaces;
using OMS.API.Models;

namespace OMS.API.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;

    public ProductRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<bool> DeductStockAsync(
        int id,
        int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity)
            );
        }

        var affectedRows = await _context.Products
            .Where(x =>
                x.Id == id &&
                x.StockQuantity >= quantity
            )
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.StockQuantity,
                    x => x.StockQuantity - quantity
                )
            );

        return affectedRows == 1;
    }

    public async Task<bool> RestoreStockAsync(
        int id,
        int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity)
            );
        }

        var affectedRows = await _context.Products
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.StockQuantity,
                    x => x.StockQuantity + quantity
                )
            );

        return affectedRows == 1;
    }
}