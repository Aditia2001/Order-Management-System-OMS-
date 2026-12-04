using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OMS.API.DTOs.Orders;

namespace OMS.API.Helpers;

public static class RequestHashHelper
{
    public static string Generate(CreateOrderRequest request)
    {
        var normalizedRequest = new
        {
            request.CustomerId,

            ShippingAddress = request.ShippingAddress.Trim(),

            Items = request.Items
                .OrderBy(x => x.ProductId)
                .Select(x => new
                {
                    x.ProductId,
                    x.Quantity
                })
                .ToList()
        };

        var json = JsonSerializer.Serialize(
            normalizedRequest
        );

        var bytes = Encoding.UTF8.GetBytes(json);

        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}