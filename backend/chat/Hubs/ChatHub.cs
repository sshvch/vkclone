using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Chat.Services;
using Shared.Errors;

namespace Chat.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly ChatService _chatService;

    public ChatHub(ChatService chat)
    {
        _chatService = chat;
    }

    // Отправить сообщение
    public async Task SendMessage(string toUserId, string text)
    {
        var fromUserId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(fromUserId))
            throw new HubException("Не авторизован");

        try
        {
            var message = await _chatService.SendAsync(fromUserId, toUserId, text);

            await Clients.User(toUserId).SendAsync("ReceiveMessage", message);
            await Clients.Caller.SendAsync("ReceiveMessage", message);
        }
        catch (AppException ex)
        {
            throw new HubException(ex.Message);
        }
    }
}
