using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OMS.API.DTOs.Orders;
using OMS.API.Enums;
using OMS.API.Exceptions;
using OMS.API.Helpers;
using OMS.API.Interfaces;
using OMS.API.Models;
using OMS.API.DTOs.Common;

namespace OMS.API.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;

    private readonly IProductRepository _productRepository;

    private readonly ICustomerRepository _customerRepository;

    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        ICustomerRepository customerRepository,
        ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _logger = logger;
    }

  // Create order
  public async Task<CreateOrderResult> CreateAsync(
      CreateOrderRequest request,
      string idempotencyKey,
      int userId)
  {
    // 1. Validate idempotency key
    if (string.IsNullOrWhiteSpace(idempotencyKey) ||
        idempotencyKey.Length > 100)
    {
      throw new ApiException(
          StatusCodes.Status400BadRequest,
          "A valid Idempotency-Key is required."
      );
    }

    idempotencyKey = idempotencyKey.Trim();

    // 2. Validate order items
    ValidateOrderItems(request);

    // 3. Generate request hash
    var requestHash = RequestHashHelper.Generate(request);

    // 4. Check existing order
    var existingOrder = await _orderRepository
        .GetByIdempotencyKeyAsync(idempotencyKey);

    if (existingOrder != null)
    {
      return HandleExistingOrder(
          existingOrder,
          requestHash,
          userId
      );
    }

    // 5. Validate customer
    var customerExists = await _customerRepository
        .ExistsAsync(request.CustomerId);

    if (!customerExists)
    {
      throw new ApiException(
          StatusCodes.Status404NotFound,
          "Customer not found."
      );
    }

    // 6. Prepare order
    var orderId = Guid.NewGuid();

    var now = DateTime.UtcNow;

    var order = new Order
    {
      Id = orderId,

      Code = CodeHelper.GenerateOrderCode(orderId),

      CustomerId = request.CustomerId,

      ShippingAddress = request.ShippingAddress.Trim(),

      Status = OrderStatus.Pending,

      IdempotencyKey = idempotencyKey,

      RequestHash = requestHash,

      CreatedBy = userId,

      UpdatedBy = null,

      CreatedAt = now,

      UpdatedAt = now
    };

    var orderItems = new List<OrderItem>();

    var duplicateKeyDetected = false;

    // 7. Begin database transaction
    await using (
        var transaction = await _orderRepository
            .BeginTransactionAsync())
    {
      try
      {
        // 8. Insert order header
        await _orderRepository.AddAsync(order);

        await _orderRepository.SaveChangesAsync();

        // 9. Process products in consistent order
        foreach (var item in request.Items
            .OrderBy(x => x.ProductId))
        {
          var product = await _productRepository
              .GetByIdAsync(item.ProductId);

          if (product == null)
          {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                $"Product {item.ProductId} not found."
            );
          }

          // Atomic stock deduction
          var stockDeducted = await _productRepository
              .DeductStockAsync(
                  item.ProductId,
                  item.Quantity
              );

          if (!stockDeducted)
          {
            throw new ApiException(
                StatusCodes.Status422UnprocessableEntity,
                $"Insufficient stock for product {product.Code}."
            );
          }

          orderItems.Add(new OrderItem
          {
            OrderId = order.Id,

            ProductId = product.Id,

            Quantity = item.Quantity,

            UnitPrice = product.Price
          });
        }

        // 10. Insert order items
        await _orderRepository.AddItemsAsync(
            orderItems
        );

        await _orderRepository.SaveChangesAsync();

        // 11. Commit transaction
        await transaction.CommitAsync();
      }
      catch (DbUpdateException ex)
          when (IsUniqueConstraintViolation(ex))
      {
        await transaction.RollbackAsync();

        _orderRepository.ClearTracking();

        duplicateKeyDetected = true;
      }
      catch
      {
        await transaction.RollbackAsync();

        _orderRepository.ClearTracking();

        _logger.LogWarning(
            "Order {OrderId} transaction rolled back.",
            order.Id
        );

        throw;
      }
    }

    // 12. Handle concurrent duplicate request
    if (duplicateKeyDetected)
    {
      var duplicateOrder = await _orderRepository
          .GetByIdempotencyKeyAsync(idempotencyKey);

      if (duplicateOrder != null)
      {
        return HandleExistingOrder(
            duplicateOrder,
            requestHash,
            userId
        );
      }

      throw new ApiException(
          StatusCodes.Status409Conflict,
          "Order conflicts with existing data."
      );
    }

    // 13. Retrieve committed order
    var createdOrder = await _orderRepository
        .GetByIdAsync(order.Id);

    if (createdOrder == null)
    {
      throw new InvalidOperationException(
          "Created order could not be retrieved."
      );
    }

    _logger.LogInformation(
        "Order {OrderId} with code {OrderCode} created by user {UserId}.",
        order.Id,
        order.Code,
        userId
    );

    return new CreateOrderResult
    {
      Order = MapToResponse(createdOrder),

      IsReplay = false
    };
  }

  // Get order detail
  public async Task<OrderResponse> GetByIdAsync(Guid id)
  {
    var order = await _orderRepository.GetByIdAsync(id);

    if (order == null)
    {
      throw new ApiException(
          StatusCodes.Status404NotFound,
          "Order not found."
      );
    }

    return MapToResponse(order);
  }

  // Get orders with filtering and pagination
  public async Task<PagedResponse<OrderResponse>> GetAllAsync(
      OrderFilterRequest filter)
  {
    // Validate pagination
    if (filter.Page < 1 ||
        filter.PageSize < 1 ||
        filter.PageSize > 100)
    {
      throw new ApiException(
          StatusCodes.Status400BadRequest,
          "Invalid pagination parameters."
      );
    }

    // Validate date range
    if (filter.StartDate.HasValue &&
        filter.EndDate.HasValue &&
        filter.StartDate.Value.Date >
        filter.EndDate.Value.Date)
    {
      throw new ApiException(
          StatusCodes.Status400BadRequest,
          "Start date cannot be greater than end date."
      );
    }

    // Retrieve filtered orders
    var (items, totalCount) = await _orderRepository
        .GetAllAsync(filter);

    // Map to paginated response
    return new PagedResponse<OrderResponse>
    {
      Items = items
            .Select(MapToResponse)
            .ToList(),

      Page = filter.Page,

      PageSize = filter.PageSize,

      TotalCount = totalCount
    };
  }

  // Update order status
  public async Task<OrderResponse> UpdateStatusAsync(
      Guid id,
      UpdateOrderStatusRequest request,
      int userId)
  {
    // 1. Validate requested status
    if (!request.Status.HasValue ||
        !Enum.IsDefined(request.Status.Value))
    {
      throw new ApiException(
          StatusCodes.Status400BadRequest,
          "Invalid order status."
      );
    }

    var newStatus = request.Status.Value;

    // 2. Validate and decode row version
    var expectedRowVersion = DecodeRowVersion(
        request.RowVersion
    );

    // 3. Begin database transaction
    await using (
        var transaction = await _orderRepository
            .BeginTransactionAsync())
    {
      try
      {
        // 4. Retrieve tracked order
        var order = await _orderRepository
            .GetForUpdateAsync(id);

        if (order == null)
        {
          throw new ApiException(
              StatusCodes.Status404NotFound,
              "Order not found."
          );
        }

        // 5. Check current row version
        if (!order.RowVersion.SequenceEqual(
            expectedRowVersion))
        {
          throw new ApiException(
              StatusCodes.Status409Conflict,
              "Order has been modified by another request. Please refresh and try again."
          );
        }

        var previousStatus = order.Status;

        // 6. Validate status transition
        if (!IsValidStatusTransition(
            previousStatus,
            newStatus))
        {
          throw new ApiException(
              StatusCodes.Status422UnprocessableEntity,
              $"Cannot change order status from {previousStatus} to {newStatus}."
          );
        }

        // 7. Set expected row version
        _orderRepository.SetOriginalRowVersion(
            order,
            expectedRowVersion
        );

        // 8. Update order status and audit fields
        order.Status = newStatus;

        order.UpdatedBy = userId;

        order.UpdatedAt = DateTime.UtcNow;

        // 9. Save status before restoring stock
        await _orderRepository.SaveChangesAsync();

        // 10. Restore stock when cancelled
        if (newStatus == OrderStatus.Cancelled)
        {
          foreach (var item in order.Items
              .OrderBy(x => x.ProductId))
          {
            var restored = await _productRepository
                .RestoreStockAsync(
                    item.ProductId,
                    item.Quantity
                );

            if (!restored)
            {
              throw new InvalidOperationException(
                  $"Failed to restore stock for product {item.ProductId}."
              );
            }
          }
        }

        // 11. Commit transaction
        await transaction.CommitAsync();

        _logger.LogInformation(
            "Order {OrderId} status changed from {PreviousStatus} to {NewStatus} by user {UserId}.",
            order.Id,
            previousStatus,
            newStatus,
            userId
        );
      }
      catch
      {
        await transaction.RollbackAsync();

        _orderRepository.ClearTracking();

        _logger.LogWarning(
            "Status update transaction for order {OrderId} rolled back.",
            id
        );

        throw;
      }
    }

    // 12. Retrieve updated order
    return await GetByIdAsync(id);
  }

  // Validate order items
  private static void ValidateOrderItems(
      CreateOrderRequest request)
  {
    if (request.CustomerId <= 0 ||
        string.IsNullOrWhiteSpace(request.ShippingAddress) ||
        request.ShippingAddress.Length > 500)
    {
      throw new ApiException(
          StatusCodes.Status400BadRequest,
          "Invalid customer or shipping address."
      );
    }

    if (request.Items == null ||
        request.Items.Count == 0)
    {
      throw new ApiException(
          StatusCodes.Status400BadRequest,
          "Order must contain at least one item."
      );
    }

    if (request.Items.Any(x =>
        x == null ||
        x.ProductId <= 0 ||
        x.Quantity <= 0))
    {
      throw new ApiException(
          StatusCodes.Status400BadRequest,
          "Product ID and quantity must be greater than zero."
      );
    }

    var hasDuplicateProducts = request.Items
        .GroupBy(x => x.ProductId)
        .Any(x => x.Count() > 1);

    if (hasDuplicateProducts)
    {
      throw new ApiException(
          StatusCodes.Status400BadRequest,
          "Duplicate products are not allowed."
      );
    }
  }

    // Handle idempotency replay
    private CreateOrderResult HandleExistingOrder(
        Order order,
        string requestHash,
        int userId)
    {
        if (order.CreatedBy != userId ||
            order.RequestHash != requestHash)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "Idempotency key has already been used for another request."
            );
        }

        _logger.LogInformation(
            "Idempotent replay detected for order {OrderId}.",
            order.Id
        );

        return new CreateOrderResult
        {
            Order = MapToResponse(order),

            IsReplay = true
        };
    }

  // Detect SQL Server unique constraint violation
  private static bool IsUniqueConstraintViolation(
      DbUpdateException exception)
  {
    return exception.InnerException is SqlException sqlException
        && sqlException.Number is 2601 or 2627;
  }

  // Validate order status transition
  private static bool IsValidStatusTransition(
      OrderStatus currentStatus,
      OrderStatus newStatus)
  {
    return currentStatus switch
    {
      OrderStatus.Pending =>
          newStatus == OrderStatus.Confirmed ||
          newStatus == OrderStatus.Cancelled,

      OrderStatus.Confirmed =>
          newStatus == OrderStatus.Shipped ||
          newStatus == OrderStatus.Cancelled,

      OrderStatus.Shipped =>
          newStatus == OrderStatus.Delivered,

      _ => false
    };
  }

// Decode Base64 row version
private static byte[] DecodeRowVersion(
    string rowVersion)
{
    if (string.IsNullOrWhiteSpace(rowVersion))
    {
        throw new ApiException(
            StatusCodes.Status400BadRequest,
            "RowVersion is required."
        );
    }

    byte[] bytes;

    try
    {
        bytes = Convert.FromBase64String(rowVersion);
    }
    catch (FormatException)
    {
        throw new ApiException(
            StatusCodes.Status400BadRequest,
            "Invalid RowVersion format."
        );
    }

    if (bytes.Length != 8)
    {
        throw new ApiException(
            StatusCodes.Status400BadRequest,
            "Invalid RowVersion length."
        );
    }

    return bytes;
}

  // Map entity to response DTO
  private static OrderResponse MapToResponse(Order order)
  {
    return new OrderResponse
    {
      Id = order.Id,

      Code = order.Code,

      CustomerId = order.CustomerId,

      CustomerCode = order.Customer.Code,

      CustomerName = order.Customer.Name,

      ShippingAddress = order.ShippingAddress,

      Status = order.Status,

      CreatedAt = DateTime.SpecifyKind(
            order.CreatedAt,
            DateTimeKind.Utc
        ),

      UpdatedAt = DateTime.SpecifyKind(
            order.UpdatedAt,
            DateTimeKind.Utc
        ),

      CreatedBy = order.CreatedBy,

      CreatedByUsername = order.CreatedByUser.Username,

      UpdatedBy = order.UpdatedBy,

      UpdatedByUsername = order.UpdatedByUser?.Username,

      RowVersion = Convert.ToBase64String(
            order.RowVersion
        ),

      Items = order.Items
            .OrderBy(x => x.Id)
            .Select(x => new OrderItemResponse
            {
              Id = x.Id,

              ProductId = x.ProductId,

              ProductCode = x.Product.Code,

              ProductName = x.Product.Name,

              Quantity = x.Quantity,

              UnitPrice = x.UnitPrice
            })
            .ToList()
    };
  }
}