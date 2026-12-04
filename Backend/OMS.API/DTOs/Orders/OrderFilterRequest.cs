using System.ComponentModel.DataAnnotations;
using OMS.API.Enums;

namespace OMS.API.DTOs.Orders;

public class OrderFilterRequest
{
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; set; }

    [Range(1, int.MaxValue)]
    public int? CustomerId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}