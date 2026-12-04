using Shared.Errors;
using user.DTOs;
using user.Models;
using user.Repositories;

namespace user.Services;

public class FriendRequestService
{
    private readonly FriendshipRepository _friendshipRepository;
    private readonly UserRepository _userRepository;

    public FriendRequestService(
        FriendshipRepository friendships,
        UserRepository users)
    {
        _friendshipRepository = friendships;
        _userRepository = users;
    }

    public async Task<DtoFriendRequest> SendAsync(string fromUserId, string toUserId)
    {
        if (fromUserId == toUserId)
            throw new ValidationException("Нельзя отправить заявку самому себе");

        var me = await _userRepository.FindUserById(fromUserId)
            ?? throw new NotFoundException("Ваш профиль не найден");

        if (await _userRepository.FindUserById(toUserId) is null)
            throw new NotFoundException("Пользователь не найден");

        var existing = await _friendshipRepository.FindBetweenAsync(fromUserId, toUserId);

        if (existing?.Status == FriendshipStatus.Accepted)
            throw new ConflictException("Пользователь уже у вас в друзьях");

        if (existing?.Status == FriendshipStatus.Pending)
            throw new ConflictException("Заявка уже отправлена или ожидает ответа");

        Friendship request;

        if (existing is not null)
        {
            existing.Status = FriendshipStatus.Pending;
            existing.RequestedBy = fromUserId;
            existing.IsRead = false;
            existing.CreatedAt = DateTime.UtcNow;
            existing.UpdatedAt = DateTime.UtcNow;

            await _friendshipRepository.UpdateAsync(existing);
            request = existing;
        }
        else
        {
            var (userA, userB) = Friendship.OrderPair(fromUserId, toUserId);

            request = new Friendship
            {
                UserA = userA,
                UserB = userB,
                Status = FriendshipStatus.Pending,
                RequestedBy = fromUserId
            };

            await _friendshipRepository.CreateAsync(request);
        }

        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(fromUserId);
        return new DtoFriendRequest(request, me, friendsCount);
    }

    public async Task<List<DtoFriendRequest>> GetIncomingAsync(string userId)
    {
        var incoming = await _friendshipRepository.GetIncomingPendingAsync(userId);

        var senders = await _userRepository.FindByIdsAsync(incoming.Select(f => f.RequestedBy));
        var byId = senders.ToDictionary(u => u.Id);
        var counts = await _friendshipRepository.CountAcceptedForUsersAsync(senders.Select(u => u.Id));

        return incoming
            .Select(f => new DtoFriendRequest(
                f,
                byId.GetValueOrDefault(f.RequestedBy),
                counts.GetValueOrDefault(f.RequestedBy)))
            .ToList();
    }

    public async Task AcceptAsync(string userId, string requestId)
    {
        var request = await GetOwnPendingAsync(userId, requestId);

        request.Status = FriendshipStatus.Accepted;
        request.IsRead = true;
        request.UpdatedAt = DateTime.UtcNow;

        await _friendshipRepository.UpdateAsync(request);
    }

    public async Task DeclineAsync(string userId, string requestId)
    {
        var request = await GetOwnPendingAsync(userId, requestId);

        request.Status = FriendshipStatus.Declined;
        request.IsRead = true;
        request.UpdatedAt = DateTime.UtcNow;

        await _friendshipRepository.UpdateAsync(request);
    }

    public async Task MarkReadAsync(string userId, string requestId)
    {
        var request = await GetOwnPendingAsync(userId, requestId);

        request.IsRead = true;
        request.UpdatedAt = DateTime.UtcNow;

        await _friendshipRepository.UpdateAsync(request);
    }

    private async Task<Friendship> GetOwnPendingAsync(string userId, string requestId)
    {
        var request = await _friendshipRepository.FindByIdAsync(requestId)
            ?? throw new NotFoundException("Заявка не найдена");

        if (request.UserA != userId && request.UserB != userId)
            throw new ForbiddenException("Это не ваша заявка");

        if (request.RequestedBy == userId)
            throw new ValidationException("Нельзя принять или отклонить свою заявку");

        if (request.Status != FriendshipStatus.Pending)
            throw new ConflictException("Заявка уже обработана");

        return request;
    }
}
