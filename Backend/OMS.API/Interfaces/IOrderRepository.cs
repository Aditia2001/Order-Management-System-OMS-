using Microsoft.EntityFrameworkCore.Storage;
using OMS.API.DTOs.Orders;
using OMS.API.Models;

namespace OMS.API.Interfaces;

public interface IOrderRepository
{
    Task<IDbContextTransaction> BeginTransactionAsync();

    Task<Order?> GetByIdAsync(Guid id);

    Task<Order?> GetByIdempotencyKeyAsync(string key);

    Task<Order?> GetForUpdateAsync(Guid id);

    Task<(List<Order> Items, int TotalCount)> GetAllAsync(
        OrderFilterRequest filter
    );

    Task AddAsync(Order order);

    Task AddItemsAsync(List<OrderItem> items);

    void SetOriginalRowVersion(
        Order order,
        byte[] rowVersion
    );

    Task SaveChangesAsync();

    void ClearTracking();
}