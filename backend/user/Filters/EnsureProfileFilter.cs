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
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var principal = context.HttpContext.User;
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!string.IsNullOrEmpty(userId))
        {
            await users.EnsureProfileAsync(new UserProfileClaims(
                userId,
                principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                principal.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty,
                principal.FindFirstValue(ClaimTypes.Surname) ?? string.Empty));
        }

        await next();
    }
}
