using OMS.API.DTOs.Customers;
using OMS.API.Interfaces;

namespace OMS.API.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;

    public CustomerService(
        ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<List<CustomerResponse>> GetAllAsync()
    {
        var customers = await _customerRepository.GetAllAsync();

        return customers.Select(x => new CustomerResponse
        {
            Id = x.Id,
            Code = x.Code,
            Name = x.Name
        }).ToList();
    }
}