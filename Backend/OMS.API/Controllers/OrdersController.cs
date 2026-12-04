using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OMS.API.DTOs.Common;
using OMS.API.DTOs.Orders;
using OMS.API.Exceptions;
using OMS.API.Helpers;
using OMS.API.Interfaces;

namespace OMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    // POST: api/orders
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey)
    {
        var userId = GetCurrentUserId();

        var result = await _orderService.CreateAsync(
            request,
            idempotencyKey ?? string.Empty,
            userId
        );

        if (result.IsReplay)
        {
            return Ok(
                ApiResponse<OrderResponse>.Ok(
                    result.Order,
                    "Order already exists. Existing order returned."
                )
            );
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Order.Id },
            ApiResponse<OrderResponse>.Ok(
                result.Order,
                "Order created successfully."
            )
        );
    }

    // GET: api/orders
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] OrderFilterRequest filter)
    {
        var result = await _orderService.GetAllAsync(filter);

        return Ok(
            ApiResponse<PagedResponse<OrderResponse>>.Ok(
                result,
                "Orders retrieved successfully."
            )
        );
    }

    // GET: api/orders/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _orderService.GetByIdAsync(id);

        return Ok(
            ApiResponse<OrderResponse>.Ok(
                result,
                "Order retrieved successfully."
            )
        );
    }

    // PATCH: api/orders/{id}/status
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateOrderStatusRequest request)
    {
        var userId = GetCurrentUserId();

        var result = await _orderService.UpdateStatusAsync(
            id,
            request,
            userId
        );

        return Ok(
            ApiResponse<OrderResponse>.Ok(
                result,
                "Order status updated successfully."
            )
        );
    }

    // Get authenticated user ID from JWT
    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirstValue(
            ClaimTypes.NameIdentifier
        );

        if (!int.TryParse(userIdClaim, out var userId) ||
            userId <= 0)
        {
            throw new ApiException(
                StatusCodes.Status401Unauthorized,
                "Invalid authenticated user."
            );
        }

        return userId;
    }
}