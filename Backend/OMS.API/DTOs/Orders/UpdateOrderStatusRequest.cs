using System.ComponentModel.DataAnnotations;
using OMS.API.Enums;

namespace OMS.API.DTOs.Orders;

public class UpdateOrderStatusRequest
{
    [Required]
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; set; }

    [Required]
    public string RowVersion { get; set; } = string.Empty;
}