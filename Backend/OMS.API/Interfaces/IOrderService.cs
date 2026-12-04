using OMS.API.DTOs.Common;
using OMS.API.DTOs.Orders;

namespace OMS.API.Interfaces;

public interface IOrderService
{
    Task<CreateOrderResult> CreateAsync(
        CreateOrderRequest request,
        string idempotencyKey,
        int userId
    );

    Task<OrderResponse> GetByIdAsync(Guid id);

    Task<PagedResponse<OrderResponse>> GetAllAsync(
        OrderFilterRequest filter
    );

    Task<OrderResponse> UpdateStatusAsync(
        Guid id,
        UpdateOrderStatusRequest request,
        int userId
    );
}