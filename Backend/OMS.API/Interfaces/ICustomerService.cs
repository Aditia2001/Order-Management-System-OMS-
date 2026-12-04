using OMS.API.DTOs.Customers;

namespace OMS.API.Interfaces;

public interface ICustomerService
{
    Task<List<CustomerResponse>> GetAllAsync();
}