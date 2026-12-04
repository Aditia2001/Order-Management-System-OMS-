using OMS.API.Models;

namespace OMS.API.Interfaces;

public interface ICustomerRepository
{
    Task<List<Customer>> GetAllAsync();

    Task<bool> ExistsAsync(int id);
}