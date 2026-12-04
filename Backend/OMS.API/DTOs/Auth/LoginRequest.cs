using System.ComponentModel.DataAnnotations;

namespace OMS.API.DTOs.Auth;

public class LoginRequest
{
    [Required]
    [StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string Password { get; set; } = string.Empty;
}