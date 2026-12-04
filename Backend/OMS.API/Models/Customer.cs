namespace OMS.API.Models;

public class Customer
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public ICollection<Order> Orders { get; set; }
        = new List<Order>();
}