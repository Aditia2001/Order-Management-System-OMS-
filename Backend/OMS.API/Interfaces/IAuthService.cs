using OMS.API.DTOs.Auth;

namespace OMS.API.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
}