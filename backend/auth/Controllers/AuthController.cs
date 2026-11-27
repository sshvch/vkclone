using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using auth.DTOs.Auth;
using auth.Services;
using Shared.Security;

namespace auth.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthControllers : ControllerBase
{
    private readonly AuthService _authService;

    public AuthControllers(AuthService authService)
    {
        _authService = authService;
    }

    // Текущий пользователь
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var user = await _authService.GetUserByIdAsync(User.GetUserId());
        return Ok(user);
    }

    // Регистрация
    [HttpPost("regist")]
    public async Task<IActionResult> CreateUser([FromBody] DtoCreateUser request)
    {
        var result = await _authService.CreateUserAsync(request);
        return Ok(result);
    }

    // Вход
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] DtoLoginUser request)
    {
        var token = await _authService.CreateTokenAsync(request.email, request.password);
        return Ok(new { token });
    }
}
