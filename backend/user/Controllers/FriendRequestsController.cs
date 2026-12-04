using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Security;
using user.Services;

namespace user.Controllers;

[ApiController]
[Authorize]
[Route("api/users/me/friend-requests")]
public class FriendRequestsController : ControllerBase
{
    private readonly FriendRequestService _friendRequestService;

    public FriendRequestsController(FriendRequestService friendRequests)
    {
        _friendRequestService = friendRequests;
    }

    // Отправить заявку
    [HttpPost("{userId}")]
    public async Task<IActionResult> Send(string userId)
    {
        var request = await _friendRequestService.SendAsync(User.GetUserId(), userId);
        return Ok(request);
    }

    // Входящие заявки
    [HttpGet]
    public async Task<IActionResult> GetIncoming()
    {
        var requests = await _friendRequestService.GetIncomingAsync(User.GetUserId());
        return Ok(requests);
    }

    // Принять заявку
    [HttpPost("{id}/accept")]
    public async Task<IActionResult> Accept(string id)
    {
        await _friendRequestService.AcceptAsync(User.GetUserId(), id);
        return NoContent();
    }

    // Отклонить заявку
    [HttpPost("{id}/decline")]
    public async Task<IActionResult> Decline(string id)
    {
        await _friendRequestService.DeclineAsync(User.GetUserId(), id);
        return NoContent();
    }

    // Отметить заявку прочитанной
    [HttpPost("{id}/read")]
    public async Task<IActionResult> MarkRead(string id)
    {
        await _friendRequestService.MarkReadAsync(User.GetUserId(), id);
        return NoContent();
    }
}
