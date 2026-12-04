using Microsoft.AspNetCore.Identity;
using OMS.API.DTOs.Auth;
using OMS.API.Exceptions;
using OMS.API.Helpers;
using OMS.API.Interfaces;
using OMS.API.Models;

namespace OMS.API.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;

    private readonly JwtHelper _jwtHelper;

    private readonly IPasswordHasher<User> _passwordHasher;

    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        JwtHelper jwtHelper,
        IPasswordHasher<User> passwordHasher,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _jwtHelper = jwtHelper;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request)
    {
        var user = await _userRepository
            .GetByUsernameAsync(request.Username.Trim());

        if (user == null)
        {
            throw new ApiException(
                StatusCodes.Status401Unauthorized,
                "Invalid username or password."
            );
        }

        var verificationResult = _passwordHasher
            .VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password
            );

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            throw new ApiException(
                StatusCodes.Status401Unauthorized,
                "Invalid username or password."
            );
        }

        var response = _jwtHelper.GenerateToken(user);

        _logger.LogInformation(
            "User {UserId} logged in successfully.",
            user.Id
        );

        return response;
    }
}