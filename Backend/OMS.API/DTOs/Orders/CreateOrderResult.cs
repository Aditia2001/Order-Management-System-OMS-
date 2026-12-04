namespace OMS.API.DTOs.Orders;

public class CreateOrderResult
{
    public OrderResponse Order { get; set; } = null!;

    public bool IsReplay { get; set; }
}