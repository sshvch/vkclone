using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Chat.Services;
using Shared.Security;

namespace Chat.Controllers;

[ApiController]
[Authorize]
[Route("api/messages")]
public class MessagesController : ControllerBase
{
    private readonly ChatService _chat;

    public MessagesController(ChatService chat)
    {
        _chat = chat;
    }

    // История переписки с пользователем
    [HttpGet("{peerId}")]
    public async Task<IActionResult> GetHistory(string peerId, [FromQuery] int limit = 100)
    {
        limit = Math.Clamp(limit, 1, 200);

        var messages = await _chat.GetHistoryAsync(User.GetUserId(), peerId, limit);
        return Ok(messages);
    }
}
