using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Chat.Services;
using Shared.Security;

namespace Chat.Controllers;

// HTTP-контроллер истории сообщений; доступен только авторизованным.
[ApiController]
[Authorize]
[Route("api/messages")]
public class MessagesController : ControllerBase
{
    private readonly ChatService _chatService;

    // Получаем сервис чата через DI.
    public MessagesController(ChatService chat)
    {
        _chatService = chat;
    }

    // История переписки с пользователем
    // Возвращает последние сообщения между текущим пользователем и собеседником.
    [HttpGet("{peerId}")]
    public async Task<IActionResult> GetHistory(string peerId, [FromQuery] int limit = 100)
    {
        // Ограничиваем размер выборки, чтобы не отдавать слишком много за раз.
        limit = Math.Clamp(limit, 1, 200);

        var messages = await _chatService.GetHistoryAsync(User.GetUserId(), peerId, limit);
        return Ok(messages);
    }
}
