using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Filters;
using user.Services;

namespace user.Filters;

/// <summary>
/// Перед выполнением любого запроса к user-сервису гарантирует,
/// что профиль текущего пользователя существует. Контроллеры
/// об этом больше не думают.
/// </summary>
public sealed class EnsureProfileFilter(UserService users) : IAsyncActionFilter
{
    // Достаём id из токена и при необходимости создаём профиль,
    // затем передаём управление дальше по цепочке.
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var principal = context.HttpContext.User;
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        // Без id в токене профиль создавать не из чего — просто идём дальше.
        if (!string.IsNullOrEmpty(userId))
        {
            // Данные имени/фамилии берём из claim'ов токена.
            await users.EnsureProfileAsync(new UserProfileClaims(
                userId,
                principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                principal.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty,
                principal.FindFirstValue(ClaimTypes.Surname) ?? string.Empty));
        }

        await next();
    }
}
