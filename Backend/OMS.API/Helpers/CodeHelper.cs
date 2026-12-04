namespace OMS.API.Helpers;

public static class CodeHelper
{
    public static string GenerateOrderCode(Guid id)
    {
        return $"ORD-{id:N}".ToUpperInvariant();
    }
}