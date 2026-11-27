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
    private readonly FriendRequestService _friendRequests;

    public FriendRequestsController(FriendRequestService friendRequests)
    {
        _friendRequests = friendRequests;
    }

    // Отправить заявку
    [HttpPost("{userId}")]
    public async Task<IActionResult> Send(string userId)
    {
        var request = await _friendRequests.SendAsync(User.GetUserId(), userId);
        return Ok(request);
    }

    // Входящие заявки
    [HttpGet]
    public async Task<IActionResult> GetIncoming()
    {
        var requests = await _friendRequests.GetIncomingAsync(User.GetUserId());
        return Ok(requests);
    }

    // Принять заявку
    [HttpPost("{id}/accept")]
    public Task<IActionResult> Accept(string id) => Process(id, _friendRequests.AcceptAsync);

    // Отклонить заявку
    [HttpPost("{id}/decline")]
    public Task<IActionResult> Decline(string id) => Process(id, _friendRequests.DeclineAsync);

    // Отметить заявку прочитанной
    [HttpPost("{id}/read")]
    public Task<IActionResult> MarkRead(string id) => Process(id, _friendRequests.MarkReadAsync);

    private async Task<IActionResult> Process(
        string id,
        Func<string, string, Task> action)
    {
        await action(User.GetUserId(), id);
        return NoContent();
    }
}
