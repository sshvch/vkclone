using Shared.Errors;
using user.DTOs;
using user.Models;
using user.Repositories;

namespace user.Services;

// Логика заявок в друзья: отправка, получение входящих,
// принятие, отклонение и отметка прочитанной.
public class FriendRequestService
{
    private readonly FriendshipRepository _friendshipRepository;
    private readonly UserRepository _userRepository;

    // Получаем репозитории связей и пользователей через DI.
    public FriendRequestService(
        FriendshipRepository friendships,
        UserRepository users)
    {
        _friendshipRepository = friendships;
        _userRepository = users;
    }

    // Отправляет заявку от текущего пользователя другому.
    public async Task<DtoFriendRequest> SendAsync(string fromUserId, string toUserId)
    {
        // Заявку самому себе отправлять нельзя.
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

        // Если связь уже была (например, отклонённая), переиспользуем её,
        // а не создаём новую запись для той же пары.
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
            // Новую пару сохраняем в отсортированном порядке.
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

        // В карточке отправителя показываем актуальное число его друзей.
        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(fromUserId);
        return new DtoFriendRequest(request, me, friendsCount);
    }

    // Возвращает входящие заявки вместе с данными отправителей.
    public async Task<List<DtoFriendRequest>> GetIncomingAsync(string userId)
    {
        var incoming = await _friendshipRepository.GetIncomingPendingAsync(userId);

        // Одним запросом достаём всех отправителей и их количество друзей,
        // чтобы не делать запрос на каждую заявку.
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

    // Принимает входящую заявку и превращает её в дружбу.
    public async Task AcceptAsync(string userId, string requestId)
    {
        var request = await GetOwnPendingAsync(userId, requestId);

        request.Status = FriendshipStatus.Accepted;
        request.IsRead = true;
        request.UpdatedAt = DateTime.UtcNow;

        await _friendshipRepository.UpdateAsync(request);
    }

    // Отклоняет входящую заявку.
    public async Task DeclineAsync(string userId, string requestId)
    {
        var request = await GetOwnPendingAsync(userId, requestId);

        request.Status = FriendshipStatus.Declined;
        request.IsRead = true;
        request.UpdatedAt = DateTime.UtcNow;

        await _friendshipRepository.UpdateAsync(request);
    }

    // Отмечает входящую заявку прочитанной, не меняя её статус.
    public async Task MarkReadAsync(string userId, string requestId)
    {
        var request = await GetOwnPendingAsync(userId, requestId);

        request.IsRead = true;
        request.UpdatedAt = DateTime.UtcNow;

        await _friendshipRepository.UpdateAsync(request);
    }

    // Находит заявку и проверяет, что её можно обработать именно этому пользователю.
    private async Task<Friendship> GetOwnPendingAsync(string userId, string requestId)
    {
        var request = await _friendshipRepository.FindByIdAsync(requestId)
            ?? throw new NotFoundException("Заявка не найдена");

        // Пользователь должен быть одним из участников связи.
        if (request.UserA != userId && request.UserB != userId)
            throw new ForbiddenException("Это не ваша заявка");

        // Свою же исходящую заявку принимать/отклонять нельзя.
        if (request.RequestedBy == userId)
            throw new ValidationException("Нельзя принять или отклонить свою заявку");

        // Обработать можно только заявку, которая ещё ждёт ответа.
        if (request.Status != FriendshipStatus.Pending)
            throw new ConflictException("Заявка уже обработана");

        return request;
    }
}
