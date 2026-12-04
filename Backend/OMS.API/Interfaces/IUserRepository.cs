using OMS.API.Models;

namespace OMS.API.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username);
}