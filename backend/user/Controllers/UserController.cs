using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Security;
using user.DTOs;
using user.Services;

namespace user.Controllers;

// HTTP-точка входа для профиля пользователя: свой профиль,
// редактирование, аватар, список людей, друзья и чужие профили.
[ApiController]
[Authorize]
[Route("api/users")]
public class UserController : ControllerBase
{
    private readonly UserService _userService;

    // Получаем сервис профилей через DI.
    public UserController(UserService userService)
    {
        _userService = userService;
    }

    // Мой профиль
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var user = await _userService.GetProfileAsync(User.GetUserId());
        return Ok(user);
    }

    // Редактировать профиль
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] DtoUpdateProfile request)
    {
        var user = await _userService.UpdateProfileAsync(User.GetUserId(), request);
        return Ok(user);
    }

    // Загрузить аватар
    [HttpPost("profile/avatar")]
    public async Task<IActionResult> UploadAvatar(IFormFile file)
    {
        var user = await _userService.UpdateAvatarAsync(User.GetUserId(), file);
        return Ok(user);
    }

    // Удалить аватар
    [HttpDelete("profile/avatar")]
    public async Task<IActionResult> DeleteAvatar()
    {
        var user = await _userService.DeleteAvatarAsync(User.GetUserId());
        return Ok(user);
    }

    // Список пользователей: поиск и пагинация
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        // Защищаемся от некорректных параметров: страница не меньше 1,
        // размер страницы ограничен диапазоном 1..50.
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var (items, total) = await _userService.GetUsersAsync(
            User.GetUserId(), page, pageSize, search);

        return Ok(new { items, total, page, pageSize });
    }

    // Пакетная загрузка авторов: /api/users/batch?ids=id1,id2
    [HttpGet("batch")]
    public async Task<IActionResult> GetByIds([FromQuery] string? ids)
    {
        // Разбиваем строку по запятым, убираем пустые и повторяющиеся id.
        // Ограничение в 100 штук не даёт одному запросу раздуться.
        var parsed = (ids ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct()
            .Take(100)
            .ToList();

        // Если после разбора ничего не осталось — сразу отдаём пустой список.
        if (parsed.Count == 0)
            return Ok(Array.Empty<DtoUserListItem>());

        var users = await _userService.GetByIdsAsync(User.GetUserId(), parsed);
        return Ok(users);
    }

    // Мои друзья
    [HttpGet("me/friends")]
    public async Task<IActionResult> GetFriends()
    {
        var friends = await _userService.GetFriendsAsync(User.GetUserId());
        return Ok(friends);
    }

    // Профиль другого пользователя
    [HttpGet("{id}")]
    public async Task<IActionResult> GetUser(string id)
    {
        var user = await _userService.GetPublicUserAsync(User.GetUserId(), id);
        return Ok(user);
    }

    // Удалить из друзей
    [HttpDelete("me/friends/{id}")]
    public async Task<IActionResult> RemoveFriend(string id)
    {
        await _userService.RemoveFriendAsync(User.GetUserId(), id);
        return NoContent();
    }
}
