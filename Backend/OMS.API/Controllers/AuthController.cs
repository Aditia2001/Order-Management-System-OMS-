using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OMS.API.DTOs.Auth;
using OMS.API.Helpers;
using OMS.API.Interfaces;

namespace OMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);

        return Ok(
            ApiResponse<LoginResponse>.Ok(
                result,
                "Login successful."
            )
        );
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier
        );

        var username = User.FindFirstValue(
            ClaimTypes.Name
        );

        var result = new
        {
            UserId = int.Parse(userId!),
            Username = username
        };

        return Ok(
            ApiResponse<object>.Ok(result)
        );
    }
}