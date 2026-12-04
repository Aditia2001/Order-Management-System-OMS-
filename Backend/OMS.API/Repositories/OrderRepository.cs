using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using OMS.API.Data;
using OMS.API.DTOs.Orders;
using OMS.API.Interfaces;
using OMS.API.Models;

namespace OMS.API.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _context;

    public OrderRepository(AppDbContext context)
    {
        _context = context;
    }

    // Begin database transaction
    public async Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return await _context.Database
            .BeginTransactionAsync();
    }

    // Query with relationships
    private IQueryable<Order> GetDetailQuery()
    {
        return _context.Orders
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.CreatedByUser)
            .Include(x => x.UpdatedByUser)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product);
    }

    // Get order detail
    public async Task<Order?> GetByIdAsync(Guid id)
    {
        return await GetDetailQuery()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    // Find existing idempotency key
    public async Task<Order?> GetByIdempotencyKeyAsync(
        string key)
    {
        return await GetDetailQuery()
            .FirstOrDefaultAsync(
                x => x.IdempotencyKey == key
            );
    }

    // Get tracked order for status update
    public async Task<Order?> GetForUpdateAsync(Guid id)
    {
        return await _context.Orders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    // Get orders with filtering and pagination
    public async Task<(List<Order> Items, int TotalCount)>
        GetAllAsync(OrderFilterRequest filter)
    {
        var query = GetDetailQuery();

        // Filter by status
        if (filter.Status.HasValue)
        {
            query = query.Where(
                x => x.Status == filter.Status.Value
            );
        }

        // Filter by customer
        if (filter.CustomerId.HasValue)
        {
            query = query.Where(
                x => x.CustomerId == filter.CustomerId.Value
            );
        }

        // Filter by start date
        if (filter.StartDate.HasValue)
        {
            var startDate = filter.StartDate.Value.Date;

            query = query.Where(
                x => x.CreatedAt >= startDate
            );
        }

        // Filter by end date
        if (filter.EndDate.HasValue)
        {
            var endDate = filter.EndDate.Value.Date;

            if (endDate < DateTime.MaxValue.Date)
            {
                var nextDay = endDate.AddDays(1);

                query = query.Where(
                    x => x.CreatedAt < nextDay
                );
            }
        }

        // Count filtered records
        var totalCount = await query.CountAsync();

        // Calculate pagination offset
        var offset =
            ((long)filter.Page - 1) * filter.PageSize;

        if (offset >= totalCount)
        {
            return (new List<Order>(), totalCount);
        }

        // Apply sorting and pagination
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((int)offset)
            .Take(filter.PageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    // Add order
    public async Task AddAsync(Order order)
    {
        await _context.Orders.AddAsync(order);
    }

    // Add order items
    public async Task AddItemsAsync(
        List<OrderItem> items)
    {
        await _context.OrderItems.AddRangeAsync(items);
    }

    // Set expected row version
    public void SetOriginalRowVersion(
        Order order,
        byte[] rowVersion)
    {
        _context.Entry(order)
            .Property(x => x.RowVersion)
            .OriginalValue = rowVersion;
    }

    // Save changes
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    // Clear tracked entities
    public void ClearTracking()
    {
        _context.ChangeTracker.Clear();
    }
}