using OMS.API.Enums;

namespace OMS.API.DTOs.Orders;

public class OrderResponse
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public string CustomerCode { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string ShippingAddress { get; set; } = string.Empty;

    public OrderStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int CreatedBy { get; set; }

    public string CreatedByUsername { get; set; } = string.Empty;

    public int? UpdatedBy { get; set; }

    public string? UpdatedByUsername { get; set; }

    public string RowVersion { get; set; } = string.Empty;

    public List<OrderItemResponse> Items { get; set; } = new();

    public decimal TotalAmount => Items.Sum(x => x.Subtotal);
}